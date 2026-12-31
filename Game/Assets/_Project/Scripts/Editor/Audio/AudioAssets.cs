using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Idukki.Audio;
using Idukki.Rules.Vehicles;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;

namespace Idukki.Editor.Audio
{
    /// <summary>
    /// Editor side of the game's sound: the one Audio Mixer and its groups (docs/standards/AUDIO.md), and an offline renderer that
    /// writes the vehicle sound to WAV files so it can be checked and listened to without running the game.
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
            if (!mixer)
            {
                Build();
                mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath);
            }
            foreach (string name in new[] { "MasterVolume", "MusicVolume", "SfxVolume", "AmbienceVolume", "VoiceVolume", "UiVolume" })
            {
                if (!mixer.GetFloat(name, out _))
                {
                    throw new InvalidOperationException(
                        "Audio mixer has no exposed parameter " + name + ": delete " + MixerPath + " and import again."
                    );
                }
            }

            return mixer;
        }

        [Serializable]
        sealed class SoundSheet
        {
            public EngineRow[] pulling;
            public EngineRow[] coasting;
            public float startFiresAt;
            public float idleRpm;
            public float idleNote;
            public float noteRise;
            public float revRange;
        }

        [Serializable]
        sealed class EngineRow
        {
            public string file;
            public float note;
        }

        public static VehicleSoundBank JeepSounds() => VehicleSounds("Jeep");

        public static VehicleSoundBank AutoSounds() => VehicleSounds("Auto");

        /// <summary>The bus: the jeep's diesel recordings, played deeper and over a bus's range of revs, until there are recordings of a bus.</summary>
        public static VehicleSoundBank BusSounds()
        {
            const string path = "Assets/_Project/Audio/Vehicles/SB_Bus.asset";
            VehicleSoundBank jeep = JeepSounds();
            var bank = AssetDatabase.LoadAssetAtPath<VehicleSoundBank>(path);
            if (!bank)
            {
                bank = ScriptableObject.CreateInstance<VehicleSoundBank>();
                AssetDatabase.CreateAsset(bank, path);
            }
            EditorUtility.CopySerialized(jeep, bank);
            bank.name = "SB_Bus";
            bank.IdleRpm = 600f;
            bank.IdleNote = jeep.IdleNote * 0.72f;
            bank.RevRange = 1700f;
            EditorUtility.SetDirty(bank);
            AssetDatabase.SaveAssetIfDirty(bank);
            return bank;
        }

        /// <summary>A vehicle's recordings as one asset, rebuilt from the files and the sheet that Tools/audio/make_vehicle_sounds.py writes beside
        /// them.</summary>
        static VehicleSoundBank VehicleSounds(string vehicle)
        {
            string folder = "Assets/_Project/Audio/Vehicles/" + vehicle + "/";
            AudioClip Clip(string name)
            {
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(folder + name + ".wav");
                if (!clip)
                {
                    throw new FileNotFoundException("Vehicle sound missing: " + name);
                }

                return clip;
            }
            AudioClip Part(string name) => Clip("SFX_" + vehicle + "_" + name);
            VehicleSoundBank.EngineLoop[] Loops(EngineRow[] rows) =>
                Array.ConvertAll(rows, r => new VehicleSoundBank.EngineLoop { Clip = Clip(r.file), Note = r.note });
            string path = folder + "SB_" + vehicle + ".asset";
            var bank = AssetDatabase.LoadAssetAtPath<VehicleSoundBank>(path);
            if (!bank)
            {
                bank = ScriptableObject.CreateInstance<VehicleSoundBank>();
                AssetDatabase.CreateAsset(bank, path);
            }
            var sheet = JsonUtility.FromJson<SoundSheet>(File.ReadAllText(folder + vehicle.ToLowerInvariant() + "_sounds.json"));
            bank.Pulling = Loops(sheet.pulling);
            bank.Coasting = Loops(sheet.coasting);
            bank.StartFiresAt = sheet.startFiresAt;
            bank.IdleRpm = sheet.idleRpm;
            bank.IdleNote = sheet.idleNote;
            bank.NoteRise = sheet.noteRise;
            bank.RevRange = sheet.revRange;
            bank.Tyres = Part("Tyres");
            bank.Gravel = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/Vehicles/SFX_Tyres_Gravel.wav");
            bank.Mud = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/Vehicles/SFX_Tyres_Mud.wav");
            bank.Rattle = Part("Rattle");
            bank.Horn = Part("Horn");
            bank.Start = Part("Start");
            bank.Stop = Part("Stop");
            bank.Lever = Part("Lever");
            EditorUtility.SetDirty(bank);
            AssetDatabase.SaveAssetIfDirty(bank);
            return bank;
        }

        /// <summary>Every short effect, grouped by file name: SFX_[Group]_[number].wav in Audio/Effects (written by Tools/audio/make_effects.py).</summary>
        public static SoundSet Effects()
        {
            const string folder = "Assets/_Project/Audio/Effects";
            var groups = new SortedDictionary<string, List<AudioClip>>();
            foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { folder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                string name = Path.GetFileNameWithoutExtension(path).Substring(4);
                name = name.Substring(0, name.LastIndexOf('_'));
                if (!groups.TryGetValue(name, out var list))
                {
                    groups[name] = list = new List<AudioClip>();
                }

                list.Add(AssetDatabase.LoadAssetAtPath<AudioClip>(path));
            }
            string at = folder + "/SS_Effects.asset";
            var set = AssetDatabase.LoadAssetAtPath<SoundSet>(at);
            if (!set)
            {
                set = ScriptableObject.CreateInstance<SoundSet>();
                AssetDatabase.CreateAsset(set, at);
            }
            var all = new List<SoundSet.Group>();
            foreach (var pair in groups)
            {
                pair.Value.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
                all.Add(new SoundSet.Group { Name = pair.Key, Clips = pair.Value.ToArray() });
            }
            set.Groups = all.ToArray();
            EditorUtility.SetDirty(set);
            AssetDatabase.SaveAssetIfDirty(set);
            return set;
        }

        public static AudioMixerGroup Group(string name)
        {
            AudioMixerGroup[] found = Mixer().FindMatchingGroups("Master/" + name);
            if (found.Length == 0)
            {
                throw new InvalidOperationException("Audio mixer has no group " + name);
            }

            return found[0];
        }

        // Unity has no public API for creating a mixer with groups, so this uses the editor's own (internal) mixer controller.
        static void Build()
        {
            Assembly editor = typeof(UnityEditor.Editor).Assembly;
            Type controllerType = editor.GetType("UnityEditor.Audio.AudioMixerController", true);
            Type groupType = editor.GetType("UnityEditor.Audio.AudioMixerGroupController", true);
            Type pathType = editor.GetType("UnityEditor.Audio.AudioGroupParameterPath", true);
            object controller = controllerType.GetMethod("CreateMixerControllerAtPath", Any).Invoke(null, new object[] { MixerPath });
            object master = controllerType.GetProperty("masterGroup", Any).GetValue(controller);
            var groups = new List<(string name, object group)> { ("Master", master) };
            foreach (string name in Groups)
            {
                object group = controllerType.GetMethod("CreateNewGroup", Any).Invoke(controller, new object[] { name, false });
                controllerType.GetMethod("AddChildToParent", Any).Invoke(controller, new[] { group, master });
                groups.Add((name, group));
            }
            var names = new Dictionary<GUID, string>();
            foreach ((string name, object group) in groups)
            {
                var guid = (GUID)groupType.GetMethod("GetGUIDForVolume", Any).Invoke(group, null);
                object path = Activator.CreateInstance(pathType, Any, null, new[] { group, guid }, null);
                controllerType.GetMethod("AddExposedParameter", Any).Invoke(controller, new[] { path });
                names[guid] =
                    (
                        name == "SFX" ? "Sfx"
                        : name == "UI" ? "Ui"
                        : name
                    ) + "Volume";
            }
            PropertyInfo exposed = controllerType.GetProperty("exposedParameters", Any);
            var list = (Array)exposed.GetValue(controller);
            Type item = list.GetType().GetElementType();
            for (int i = 0; i < list.Length; i++)
            {
                object e = list.GetValue(i);
                var guid = (GUID)item.GetField("guid", Any).GetValue(e);
                item.GetField("name", Any).SetValue(e, names[guid]);
                list.SetValue(e, i);
            }
            exposed.SetValue(controller, list);
            EditorUtility.SetDirty((UnityEngine.Object)controller);
            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset(MixerPath);
        }

        /// <summary>
        /// Writes Builds/Previews/jeep_sound.wav and auto_sound.wav: the vehicle driven by its own figures, exactly as the game mixes it. Start, idle, full
        /// throttle up through the gears, cruise, a hill that forces a change down, lifting off, bumps, horn, switch-off, then the same
        /// pull-away from the driver's seat. Run with -executeMethod; it logs when each part begins.
        /// </summary>
        public static void RenderVehiclePreview()
        {
            Drive("jeep", VehicleSpec.MahindraMajor(), JeepSounds());
            Drive("auto", VehicleSpec.BajajRE(), AutoSounds());
        }

        static void Drive(string vehicle, VehicleSpec spec, VehicleSoundBank sounds)
        {
            const int rate = 48000;
            var voice = new VehicleSoundSampler(rate, sounds.Load(), 7u) { EngineOn = false };
            var samples = new List<float>();
            float v = 0f;
            float pause = 0f;
            float slope = 0f;
            float rpm = 0f;
            int gear = 0;
            const float step = 1f / rate;
            string log = "";
            void Part(string name, float seconds, float pedal, bool horn = false, float shake = 0f)
            {
                log += $" {samples.Count / (float)rate:0.0}={name}";
                for (float t = 0f; t < seconds; t += step)
                {
                    int next = spec.NextGear(v, gear);
                    if (next != gear)
                    {
                        gear = next;
                        pause = 0.45f;
                        log += $" {samples.Count / (float)rate:0.0}=gear{gear + 1}";
                    }
                    float push = pause > 0f ? 0f : pedal;
                    pause -= step;
                    float force =
                        spec.DriveForce(v, gear) * push
                        - spec.Resistance(v) * (v > 0.05f ? 1f : 0f)
                        - slope * spec.MassKg * 9.81f
                        - (
                            push < 0.02f && v > 0.05f
                                ? spec.EngineBrakingNm * spec.GearRatios[gear] * spec.FinalDrive / spec.TyreRadius * 0.5f
                                : 0f
                        );
                    v = Mathf.Max(0f, v + force / spec.MassKg * step);
                    rpm += (spec.RpmAt(v, gear, push) - rpm) * step * 12f;
                    voice.Rpm = rpm;
                    voice.Load = push;
                    voice.SpeedKmh = v * 3.6f;
                    voice.Horn = horn;
                    voice.Gear = gear + 1;
                    voice.Shake = shake;
                    samples.Add(voice.Next());
                }
            }
            Part("off", 0.5f, 0f);
            voice.EngineOn = true;
            Part("start", 3.5f, 0f);
            int idleEnd = samples.Count;
            Part("flat-out", 15f, 1f);
            Part("cruise", 4f, 0.35f);
            slope = vehicle == "auto" ? 0.09f : 0.20f;
            Part("hill", 9f, 1f);
            slope = 0f;
            Part("bumps", 1.5f, 0.3f, false, 0.8f);
            Part("lift-off", 7f, 0f);
            v = 0f;
            gear = 0;
            Part("standing", 1.5f, 0f);
            Part("horn", 1.2f, 0f, true);
            Part("idle", 1f, 0f);
            voice.EngineOn = false;
            Part("switch-off", 3f, 0f);
            voice.Inside = true;
            voice.EngineOn = true;
            Part("inside", 1.2f, 0f);
            Part("inside-drive", 10f, 1f);

            float peak = 0f;
            double sum = 0;
            foreach (float s in samples)
            {
                peak = Mathf.Max(peak, Mathf.Abs(s));
                sum += s * s;
            }
            Directory.CreateDirectory("Builds/Previews");
            string file = "Builds/Previews/" + vehicle + "_sound.wav";
            using (var w = new BinaryWriter(File.Create(file)))
            {
                int bytes = samples.Count * 2;
                w.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
                w.Write(36 + bytes);
                w.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));
                w.Write(16);
                w.Write((short)1);
                w.Write((short)1);
                w.Write(rate);
                w.Write(rate * 2);
                w.Write((short)2);
                w.Write((short)16);
                w.Write(System.Text.Encoding.ASCII.GetBytes("data"));
                w.Write(bytes);
                foreach (float s in samples)
                {
                    w.Write((short)Mathf.RoundToInt(Mathf.Clamp(s, -1f, 1f) * 32767f));
                }
            }
            Debug.Log(
                $"IDUKKI_SOUND_OK {file} seconds={samples.Count / (float)rate:0.0} peak={peak:0.000} "
                    + $"rms={Math.Sqrt(sum / samples.Count):0.000} idleSamples={idleEnd} parts:{log}"
            );
        }
    }
}
