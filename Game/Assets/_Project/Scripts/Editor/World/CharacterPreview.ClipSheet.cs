using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Playables;
using StringComparison = System.StringComparison;

namespace Idukki.Editor.World
{
    public static partial class CharacterPreview
    {
        sealed class ClipSheet
        {
            const int w = 200;
            const int h = 200;
            GameObject _person;
            Camera _eye;
            string[] _files;
            RenderTexture _target;
            Texture2D _sheet;
            string _order;
            string _trace;
            Animator _animator;

            public void Run()
            {
                ChooseClips();
                DrawAll();
                Write();
            }

            void ChooseClips()
            {
                Stage(out _person, out _eye);
                const string folder = "Assets/_Project/Art/Characters/Human_A/Animations";
                const string licensed = "Assets/_Project/Art/Characters/Licensed/Animations";
                _files = Directory.GetFiles(folder, "*.fbx");
                System.Array.Sort(_files);
                // IDUKKI_CLIPS=Swim,Tread shows only those; a licensed clip (docs/CHARACTERS.md) is shown in the row under our own of the same name.
                string only = System.Environment.GetEnvironmentVariable("IDUKKI_CLIPS");
                if (Directory.Exists(licensed))
                {
                    _files = _files
                        .Concat(Directory.GetFiles(licensed, "*.fbx"))
                        .OrderBy(f => Path.GetFileName(f) + (f.Contains("/Licensed/") ? "~" : ""))
                        .ToArray();
                }

                if (!string.IsNullOrEmpty(only))
                {
                    _files = _files
                        .Where(f => File.Exists(f))
                        .Where(f => only.Split(',').Contains(Path.GetFileNameWithoutExtension(f).Substring("ANIM_Human_".Length)))
                        .ToArray();
                }
                _target = new RenderTexture(w, h, 24) { antiAliasing = 4 };
                _eye.targetTexture = _target;
                _eye.aspect = 1f;
                _eye.fieldOfView = 28f;
                _sheet = new Texture2D(w * Moments, h * _files.Length, TextureFormat.RGB24, false);
                _order = "";
                _trace = "";
                // IDUKKI_FOLDED=1: with the mundu folded up, as he always has it when he does more than walk.
                if (System.Environment.GetEnvironmentVariable("IDUKKI_FOLDED") == "1")
                {
                    _person.GetComponent<Idukki.People.Mundu>().Wear(true);
                }

                _eye.Render();
                _animator = _person.GetComponent<Animator>();
                _animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                _animator.applyRootMotion = false;
            }

            void DrawAll()
            {
                for (int f = 0; f < _files.Length; f++)
                {
                    DrawRow(f);
                }
            }

            void DrawRow(int f)
            {
                AnimationClip clip = null;
                foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(_files[f].Replace('\\', '/')))
                {
                    if (o is AnimationClip c && !c.name.StartsWith("__", StringComparison.Ordinal))
                    {
                        clip = c;
                    }
                }
                // In the water his feet hang this far under the surface (Rules/Water/Swimming): a line there shows whether his head is out.
                float surface =
                    clip.name == "Tread" ? Idukki.Rules.Water.Swimming.FloatUpright
                    : clip.name.StartsWith("Swim", StringComparison.Ordinal) ? Idukki.Rules.Water.Swimming.FloatFlat
                    : 0f;
                float lowest = 9f;
                float highest = 0f;
                GameObject water = null;
                if (surface > 0f)
                {
                    water = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    water.transform.position = new Vector3(-1.2f, surface, 0f);
                    water.transform.localScale = new Vector3(0.02f, 0.012f, 6f);
                }
                Transform head = _animator.GetBoneTransform(HumanBodyBones.Head);
                for (int i = 0; i < Moments; i++)
                {
                    DrawMoment(clip, i, ref lowest, head, ref highest, f);
                }
                if (water)
                {
                    Object.DestroyImmediate(water);
                }

                _order +=
                    $"{f + 1} {clip.name}{(_files[f].Contains("/Licensed/") ? " (licensed)" : "")} {clip.length:0.00}s head "
                    + $"{lowest:0.00}-{highest:0.00} m{(surface > 0f ? $" water {surface:0.00}" : "")}; ";
            }

            void DrawMoment(AnimationClip clip, int i, ref float lowest, Transform head, ref float highest, int f)
            {
                // Played as the game plays it: through his animator, on the spot (the game moves him, not the clip), so a clip's lift and its
                // place over his feet are seen as they will be.
                var graph = UnityEngine.Playables.PlayableGraph.Create("clip");
                graph.SetTimeUpdateMode(UnityEngine.Playables.DirectorUpdateMode.Manual);
                var playing = UnityEngine.Animations.AnimationClipPlayable.Create(graph, clip);
                UnityEngine.Animations.AnimationPlayableOutput.Create(graph, "out", _animator).SetSourcePlayable(playing);
                playing.SetTime(clip.length * (i + 0.5f) / Moments);
                graph.Evaluate(0f);
                _person.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                GameObject frozen = Freeze(_person);
                lowest = Mathf.Min(lowest, head.position.y);
                highest = Mathf.Max(highest, head.position.y);
                graph.Destroy();
                if (Moments > 8)
                {
                    _trace +=
                        $"{clip.length * (i + 0.5f) / Moments:0.00}s head {head.position.y:0.00} hand "
                        + $"{Ahead(_animator, HumanBodyBones.RightHand):0.00} foot {Ahead(_animator, HumanBodyBones.RightFoot):0.00} | ";
                }

                _eye.transform.position = new Vector3(4.6f, 1.1f, 0.6f);
                _eye.transform.LookAt(new Vector3(0f, 0.85f, 0f));
                _eye.Render();
                RenderTexture.active = _target;
                _sheet.ReadPixels(new Rect(0, 0, w, h), i * w, (_files.Length - 1 - f) * h);
                RenderTexture.active = null;
                Object.DestroyImmediate(frozen);
            }

            void Write()
            {
                if (_trace.Length > 0)
                {
                    Debug.Log("IDUKKI_PERSON trace " + _trace);
                }

                _sheet.Apply();
                Directory.CreateDirectory("Builds/Previews");
                File.WriteAllBytes("Builds/Previews/person_clips.png", _sheet.EncodeToPNG());
                Debug.Log("IDUKKI_PERSON clips " + _order);
            }
        }
    }
}
