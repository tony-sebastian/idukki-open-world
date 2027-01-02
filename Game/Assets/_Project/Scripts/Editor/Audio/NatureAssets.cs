using System;
using System.IO;
using Idukki.Audio;
using OpenWorld.Audio;
using UnityEditor;
using UnityEngine;

namespace Idukki.Editor.Audio
{
    /// <summary>Editor side of the nature sound: gathers the recordings into one asset, and renders minutes of standing in the hills to a file.</summary>
    public static class NatureAssets
    {
        const string Folder = "Assets/_Project/Audio/Nature/";

        /// <summary>The recordings as one asset: every SFX_Bird_[species]_[n], the breeze, and the insects.</summary>
        public static WildlifeBank Bank()
        {
            AudioClip Clip(string name)
            {
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(Folder + name + ".ogg");
                if (!clip)
                {
                    throw new FileNotFoundException("Nature sound missing: " + name);
                }

                return clip;
            }
            const string path = Folder + "WB_Highrange.asset";
            var bank = AssetDatabase.LoadAssetAtPath<WildlifeBank>(path);
            if (!bank)
            {
                bank = ScriptableObject.CreateInstance<WildlifeBank>();
                AssetDatabase.CreateAsset(bank, path);
            }
            bank.Birds = Array.ConvertAll(WildlifeSpecies.All, s =>
            {
                var clips = new System.Collections.Generic.List<AudioClip>();
                for (int i = 0; File.Exists($"{Folder}Birds/SFX_Bird_{s.Key}_{i}.ogg"); i++)
                {
                    clips.Add(Clip($"Birds/SFX_Bird_{s.Key}_{i}"));
                }

                return new WildlifeBank.Calls { Key = s.Key, Clips = clips.ToArray() };
            });
            bank.Breeze = Clip("AMB_Hills_Breeze");
            bank.Insects = new[] { Clip("AMB_Hills_Insects_A"), Clip("AMB_Hills_Insects_B") };
            EditorUtility.SetDirty(bank);
            AssetDatabase.SaveAssetIfDirty(bank);
            return bank;
        }

        /// <summary>
        /// Writes Builds/Previews/nature_plan.json: twelve minutes of what a player standing still would hear, call by call, with the
        /// levels of breeze and crickets each half second. Tools/audio/render_nature.py mixes it to a file for the owner's ears.
        /// </summary>
        public static void RenderNaturePlan()
        {
            WildlifeBank bank = Bank();
            var schedule = new WildlifeSchedule(WildlifeSpecies.All, bank.Counts(), 20261227u);
            var crickets = NatureSound.Crickets(schedule);
            var calls = new System.Collections.Generic.List<string>();
            var beds = new System.Collections.Generic.List<string>();
            Vector3 perch = default;
            const float step = 0.05f;
            for (int i = 0; i < 12 * 60 / step; i++)
            {
                float t = i * step;
                crickets.Tick(step);
                if (i % 10 == 0)
                {
                    beds.Add($"[{NatureSound.Breeze(t):0.0000},{NatureSound.InsectVolume(crickets):0.0000}]");
                }

                if (!schedule.Tick(step, out WildlifeSchedule.Call c))
                {
                    continue;
                }

                WildlifeSpecies s = WildlifeSpecies.All[c.Species];
                if (!c.SamePlace)
                {
                    perch = NatureSound.Perch(s, schedule);
                }

                float d = perch.magnitude;
                float gain =
                    s.Loudness * NatureSound.BirdLevel * schedule.Between(0.6f, 1f) * Mathf.Clamp01(1f - (d - 8f) / (s.ReachMetres - 8f));
                calls.Add(
                    $"{{\"t\":{t:0.00},\"file\":\"SFX_Bird_{s.Key}_{c.Clip}\",\"name\":\"{s.Name}\","
                        + $"\"gain\":{gain:0.000},\"pan\":{perch.x / d:0.00},\"cut\":{NatureSound.AirCutoff(d):0},\"metres\":{d:0}}}"
                );
            }
            Directory.CreateDirectory("Builds/Previews");
            File.WriteAllText(
                "Builds/Previews/nature_plan.json",
                $"{{\"calls\":[{string.Join(",\n", calls)}],\"beds\":[{string.Join(",", beds)}]}}"
            );
            Debug.Log($"IDUKKI_NATURE_OK {calls.Count} calls in 12 minutes");
        }
    }
}
