using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Idukki.Audio;
using Idukki.Vehicles;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;

namespace Idukki.Editor.Audio
{
    /// <summary>
    /// Editor side of the game's sound: the one Audio Mixer and its groups (docs/standards/AUDIO.md), and an offline renderer that
    /// writes the code-generated vehicle sound to WAV files so it can be checked and listened to without running the game.
    /// </summary>
    public static class AudioAssets
    {
        public const string MixerPath = "Assets/_Project/Audio/GameMixer.mixer";
        static readonly string[] Groups = { "Music", "SFX", "Ambience", "Voice", "UI" };
        const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

        /// <summary>The game's mixer; built on first use and then kept in the repository.</summary>
        public static AudioMixer Mixer()
        {
            var mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath);
            if (!mixer) { Build(); mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath); }
            foreach (string name in new[] { "MasterVolume", "MusicVolume", "SfxVolume", "AmbienceVolume", "VoiceVolume", "UiVolume" })
                if (!mixer.GetFloat(name, out _)) throw new InvalidOperationException("Audio mixer has no exposed parameter " + name + ": delete " + MixerPath + " and import again.");
            return mixer;
        }

        public static AudioMixerGroup Group(string name)
        {
            AudioMixerGroup[] found = Mixer().FindMatchingGroups("Master/" + name);
            if (found.Length == 0) throw new InvalidOperationException("Audio mixer has no group " + name);
            return found[0];
        }

        // Unity has no public API for creating a mixer with groups, so this uses the editor's own (internal) mixer controller.
        static void Build()
        {
            Assembly editor = typeof(UnityEditor.Editor).Assembly;
            Type controllerType = editor.GetType("UnityEditor.Audio.AudioMixerController", true), groupType = editor.GetType("UnityEditor.Audio.AudioMixerGroupController", true);
            Type pathType = editor.GetType("UnityEditor.Audio.AudioGroupParameterPath", true);
            object controller = controllerType.GetMethod("CreateMixerControllerAtPath", Any).Invoke(null, new object[] { MixerPath });
            object master = controllerType.GetProperty("masterGroup", Any).GetValue(controller);
            var groups = new List<(string name, object group)> { ("Master", master) };
            foreach (string name in Groups)
            {
                object group = controllerType.GetMethod("CreateNewGroup", Any).Invoke(controller, new object[] { name, false });
                controllerType.GetMethod("AddChildToParent", Any).Invoke(controller, new[] { group, master }); groups.Add((name, group));
            }
            var names = new Dictionary<GUID, string>();
            foreach ((string name, object group) in groups)
            {
                var guid = (GUID)groupType.GetMethod("GetGUIDForVolume", Any).Invoke(group, null);
                object path = Activator.CreateInstance(pathType, Any, null, new[] { group, guid }, null);
                controllerType.GetMethod("AddExposedParameter", Any).Invoke(controller, new[] { path });
                names[guid] = (name == "SFX" ? "Sfx" : name == "UI" ? "Ui" : name) + "Volume";
            }
            PropertyInfo exposed = controllerType.GetProperty("exposedParameters", Any); var list = (Array)exposed.GetValue(controller); Type item = list.GetType().GetElementType();
            for (int i = 0; i < list.Length; i++)
            {
                object e = list.GetValue(i); var guid = (GUID)item.GetField("guid", Any).GetValue(e);
                item.GetField("name", Any).SetValue(e, names[guid]); list.SetValue(e, i);
            }
            exposed.SetValue(controller, list);
            EditorUtility.SetDirty((UnityEngine.Object)controller); AssetDatabase.SaveAssets(); AssetDatabase.ImportAsset(MixerPath);
        }

        /// <summary>
        /// Writes Builds/Previews/bird_calls.wav: every bird in turn, one performance each, in the order of BirdCalls.All, with a second
        /// of quiet between them, and logs each call's length and measured pitch. For listening: nobody has heard these yet.
        /// </summary>
        public static void RenderBirdPreview()
        {
            const int rate = 44100; var all = new List<float>(); var report = new System.Text.StringBuilder();
            for (int b = 0; b < BirdCalls.All.Length; b++)
            {
                float[] call = BirdCalls.Render(BirdCalls.All[b], rate, (uint)(b * 31 + 5)); all.AddRange(call); for (int i = 0; i < rate; i++) all.Add(0f);
                report.Append($"{(all.Count - call.Length - rate) / (float)rate:0.0}s {BirdCalls.All[b].Bird} ({call.Length / (float)rate:0.0}s); ");
            }
            Directory.CreateDirectory("Builds/Previews"); string file = "Builds/Previews/bird_calls.wav";
            using (var w = new BinaryWriter(File.Create(file)))
            {
                int bytes = all.Count * 2; w.Write(System.Text.Encoding.ASCII.GetBytes("RIFF")); w.Write(36 + bytes); w.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt ")); w.Write(16); w.Write((short)1); w.Write((short)1);
                w.Write(rate); w.Write(rate * 2); w.Write((short)2); w.Write((short)16); w.Write(System.Text.Encoding.ASCII.GetBytes("data")); w.Write(bytes);
                foreach (float s in all) w.Write((short)Mathf.RoundToInt(Mathf.Clamp(s, -1f, 1f) * 32767f));
            }
            Debug.Log($"IDUKKI_BIRDS {BirdCalls.All.Length} birds, {all.Count / (float)rate:0} s -> {file}. Starts: {report}");
        }

        /// <summary>
        /// Writes Builds/Previews/vehicle_sound.wav: idle, a full-throttle run up through the gears, a cruise, lifting off, and the horn.
        /// Run with -executeMethod; the figures it logs (peak, level, idle firing rate) are what the sound is checked against.
        /// </summary>
        public static void RenderVehiclePreview()
        {
            const int rate = 48000; VehicleSpec spec = VehicleSpec.MahindraMajor(); var synth = new VehicleSoundSynth(rate, 4, 7u);
            var samples = new List<float>(); float v = 0f, pause = 0f; int gear = 0; const float step = 1f / rate;
            void Run(float seconds, Func<float, float> pedalAt, bool horn = false)
            {
                for (float t = 0f; t < seconds; t += step)
                {
                    float pedal = pedalAt(t); int next = spec.NextGear(v, gear); if (next != gear) { gear = next; pause = 0.45f; }
                    float push = pause > 0f ? 0f : pedal; pause -= step;
                    float force = spec.DriveForce(v, gear) * push - spec.Resistance(v) * (v > 0.05f ? 1f : 0f) - (push < 0.02f ? spec.EngineBrakingNm * spec.GearRatios[gear] * spec.FinalDrive / spec.TyreRadius * 0.5f : 0f);
                    v = Mathf.Max(0f, v + force / spec.MassKg * step);
                    synth.Rpm = spec.RpmAt(v, gear, push); synth.Load = push; synth.SpeedKmh = v * 3.6f; synth.Horn = horn; samples.Add(synth.Next());
                }
            }
            Run(4f, _ => 0f); int idleEnd = samples.Count;                 // idle
            Run(16f, _ => 1f);                                             // flat out through the gears
            Run(4f, _ => 0.35f);                                           // steady cruise
            Run(4f, _ => 0f);                                              // lift off: engine braking
            v = 0f; gear = 0; Run(1f, _ => 0f); Run(1.2f, _ => 0f, true); Run(0.4f, _ => 0f); Run(0.5f, _ => 0f, true); Run(1f, _ => 0f);      // two horn blasts at a standstill

            float peak = 0f; double sum = 0; foreach (float s in samples) { peak = Mathf.Max(peak, Mathf.Abs(s)); sum += s * s; }
            Directory.CreateDirectory("Builds/Previews"); string file = "Builds/Previews/vehicle_sound.wav";
            using (var w = new BinaryWriter(File.Create(file)))
            {
                int bytes = samples.Count * 2; w.Write(System.Text.Encoding.ASCII.GetBytes("RIFF")); w.Write(36 + bytes); w.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt ")); w.Write(16); w.Write((short)1); w.Write((short)1);
                w.Write(rate); w.Write(rate * 2); w.Write((short)2); w.Write((short)16); w.Write(System.Text.Encoding.ASCII.GetBytes("data")); w.Write(bytes);
                foreach (float s in samples) w.Write((short)Mathf.RoundToInt(Mathf.Clamp(s, -1f, 1f) * 32767f));
            }
            Debug.Log($"IDUKKI_SOUND_OK {file} seconds={samples.Count / (float)rate:0.0} peak={peak:0.000} rms={Math.Sqrt(sum / samples.Count):0.000} idleSamples={idleEnd} mixer={Mixer().name}");
        }
    }
}
