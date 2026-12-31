"""Makes sound effects from written descriptions with MOSS-SoundEffect v2.0 (OpenMOSS, Apache 2.0), on a small machine without a GPU.

One stage is in memory at a time, so 8 GB is enough; about 5 to 8 minutes a sound on two cores with AMX. Set up once, in a folder
outside the repository (MOSS_HOME, default /tmp/moss):
  git clone https://github.com/OpenMOSS/MOSS-TTS official        (used at commit 6d24d68)
  python3 -m venv v; v/bin/pip install torch transformers accelerate diffusers soundfile safetensors   (+ what official/ asks for)
  hf download OpenMOSS-Team/MOSS-SoundEffect-v2.0 --local-dir w
Then:
  v/bin/python moss_sfx.py encode jobs.json
  v/bin/python -u moss_sfx.py sound jobs.json 30 [names...]
  v/bin/python moss_sfx.py decode jobs.json                      writes MOSS_HOME/<name>.wav, 48 kHz mono
Jobs: [{"name", "seconds", "seed", "prompt"}]. The same job gives the same sound. What prompts work: docs/standards/AUDIO.md."""

import gc
import json
import os
import sys
import time
from pathlib import Path

import torch

H = os.environ.get("MOSS_HOME", "/tmp/moss")
sys.path.insert(0, H + "/official")
if not hasattr(torch.jit, "script"):
    vars(torch.jit)["script"] = lambda f=None, *a, **k: f if f is not None else (lambda g: g)
W = H + "/w"
stage, jobs = sys.argv[1], json.loads(Path(sys.argv[2]).read_text(encoding="utf-8"))
os.makedirs(H + "/lat", exist_ok=True)
torch.set_num_threads(2)


def load_model(n):
    return f"{H}/lat/{n}.pt"


def fmt(j):
    return f"{j['prompt'].strip()} duration: {float(j['seconds']):.1f}s"


def encode():
    if stage == "encode":
        from moss_soundeffect_v2.diffsynth.models.qwen3_text_encoder import Qwen3TextEncoder
        from moss_soundeffect_v2.diffsynth.prompters import WanPrompter

        p = WanPrompter(tokenizer_path=W + "/tokenizer")
        p.fetch_models(Qwen3TextEncoder(W + "/text_encoder", torch_dtype=torch.bfloat16))
        t = time.time()
        torch.save(p.encode_prompt("", positive=False, device="cpu"), load_model("_empty"))
        for j in jobs:
            torch.save(p.encode_prompt(fmt(j), positive=True, device="cpu"), load_model(j["name"] + ".ctx"))
        print("encoded", len(jobs), round(time.time() - t), "s")


def sound():
    if stage == "sound":
        from moss_soundeffect_v2.diffsynth.pipelines import wan_audio as wa
        from safetensors import safe_open

        c = json.loads(Path(W + "/transformer/config.json").read_text(encoding="utf-8"))
        torch.set_default_dtype(torch.bfloat16)
        sd = {}
        with safe_open(W + "/transformer/diffusion_pytorch_model.safetensors", "pt") as f:
            for k in f:
                sd[k] = f.get_tensor(k).to(torch.bfloat16)
        torch.set_default_dtype(torch.float32)
        from accelerate import init_empty_weights

        with init_empty_weights(include_buffers=False):
            d = wa.WanAudioModel(
                **{
                    k: (tuple(c[k]) if k == "patch_size" else c[k])
                    for k in (
                        "in_dim",
                        "out_dim",
                        "text_dim",
                        "freq_dim",
                        "eps",
                        "patch_size",
                        "has_image_input",
                        "dim",
                        "ffn_dim",
                        "num_heads",
                        "num_layers",
                    )
                },
                vae_type=c.get("vae_type", "dac"),
            )
        d.load_state_dict(wa._convert_hf_dit_state_dict(sd), assign=True)
        del sd
        gc.collect()
        d.eval()
        s = wa.FlowMatchScheduler(shift=5.0, sigma_min=0.0, extra_one_step=True)
        steps = int(sys.argv[3])
        s.set_timesteps(steps, shift=5.0)
        E = torch.load(load_model("_empty"))
        names = sys.argv[4:]
        for j in jobs:
            if names and j["name"] not in names:
                continue
            C = torch.load(load_model(j["name"] + ".ctx"))
            T = 48000 * 30 // HOP
            x = torch.randn((1, c["in_dim"], T), generator=torch.Generator().manual_seed(j.get("seed", 0)))
            t0 = time.time()
            for i, ts in enumerate(s.timesteps):
                with torch.autocast("cpu", dtype=torch.bfloat16):
                    a = wa.model_fn_wan_video(dit=d, latents=x, timestep=ts[None], context=C).float()
                    b = wa.model_fn_wan_video(dit=d, latents=x, timestep=ts[None], context=E).float()
                x = s.step(b + 4.0 * (a - b), ts, x)
                if i in (0, 4):
                    print(j["name"], "step", i + 1, round((time.time() - t0) / (i + 1), 1), "s a step", flush=True)
            torch.save(x, load_model(j["name"]))
            print(j["name"], "done", round(time.time() - t0), "s", flush=True)


def decode():
    if stage == "decode":
        import soundfile
        from moss_soundeffect_v2.diffsynth.models.dac_vae import DAC

        v = DAC.load(W + "/vae/vae_128d_48k.pth").eval()
        for j in jobs:
            if not os.path.exists(load_model(j["name"])):
                continue
            y = v.decode(torch.load(load_model(j["name"])).float())[0, 0][: int(48000 * j["seconds"])].numpy()
            soundfile.write(f"{H}/{j['name']}.wav", y, 48000)
            print(j["name"], "peak", round(float(abs(y).max()), 2))


@torch.inference_mode()
def main():
    encode()
    sound()
    decode()


HOP = 960
if __name__ == "__main__":
    main()
