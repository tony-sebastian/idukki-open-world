using System.IO;
using Idukki.Combat;
using Idukki.Rules.Combat;
using OpenWorld.Core;
using OpenWorld.Rules.Combat;
using UnityEditor;
using UnityEngine;

namespace Idukki.Editor.World
{
    public static partial class UrumiPreview
    {
        sealed class Filming
        {
            const int w = 960;
            const int h = 720;
            GameObject _person;
            Camera _eye;
            Animator _animator;
            UrumiRig _rig;
            SteelRibbon _blade;
            BladeLook _look;
            RenderTexture _target;
            Texture2D _frame;
            string _folder;
            System.Collections.Generic.List<(int what, float seconds)> _steps;
            float _now;
            float _much;
            int _n;
            int _shot;
            bool _begun;
            UrumiPose _last;
            string _log;
            bool _guard;
            float _worst;

            public void Run()
            {
                SetTheStage();
                FilmStrokes();
            }

            void SetTheStage()
            {
                CharacterPreview.Stage(out _person, out _eye);
                Object.DestroyImmediate(GameObject.Find("Plane"));
                var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
                floor.transform.localScale = Vector3.one * 5f;
                Material ground = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                ground.SetTexture(
                    "_BaseMap",
                    AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Art/ThirdParty/PolyHaven/Laterite/T_Laterite_Albedo.jpg")
                );
                ground.mainTextureScale = Vector2.one * 16f;
                ground.SetFloat("_Smoothness", 0.1f);
                floor.GetComponent<MeshRenderer>().sharedMaterial = ground;
                _animator = _person.GetComponent<Animator>();
                _animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                _animator.Rebind();
                _animator.Update(0f);
                _animator.Update(0.4f);
                _person.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                Material steel = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Generated/Materials/M_Urumi_Steel.mat");
                Material sheen = VehicleEffects.Sheen();
                _rig = new UrumiRig(_animator, _person.transform);
                _blade = new SteelRibbon();
                _look = new BladeLook(steel, sheen);
                _target = new RenderTexture(w, h, 24) { antiAliasing = 4 };
                _eye.targetTexture = _target;
                _eye.aspect = w / (float)h;
                _eye.fieldOfView = 38f;
                _frame = new Texture2D(w, h, TextureFormat.RGB24, false);
                _folder = "Builds/Previews/urumi";
                if (Directory.Exists(_folder))
                {
                    Directory.Delete(_folder, true);
                }

                Directory.CreateDirectory(_folder);
                _steps = new System.Collections.Generic.List<(int what, float seconds)>
                {
                    (-1, 0.9f),
                    (0, UrumiForm.Lasts[0]),
                    (1, UrumiForm.Lasts[1]),
                    (2, UrumiForm.Lasts[2]),
                    (-1, 1.6f),
                    (3, 3.2f),
                    (-1, 1.4f),
                };
                _now = 0f;
                _much = 0f;
                _n = 0;
                _shot = 0;
                _begun = false;
                _last = UrumiForm.Stroke(0, 0f);
                _log = "";
                _guard = false;
                _worst = 0f;
            }

            void FilmStrokes()
            {
                foreach ((int what, float seconds) in _steps)
                {
                    FilmStroke(what, seconds);
                }
                Debug.Log($"IDUKKI_URUMI {_n} pictures, stretched at most {_worst * 1000f:0.0} mm;{_log}");
            }

            void FilmStroke(int what, float seconds)
            {
                UrumiPose from = _last;
                float top = 0f;
                float far = 0f;
                if (what >= 0 != _guard)
                {
                    _guard = what >= 0;
                    _animator.CrossFadeInFixedTime(_guard ? "Guard" : "Locomotion", _guard ? 0.12f : 0.4f, 0);
                }
                for (float t = 0f; t < seconds; t += 1f / 60f)
                {
                    FilmMoment(what, t, from, ref top, ref far);
                }
                _log += $" [{what}: tip {top:0.0} m/s, out to {far:0.00} m]";
            }

            void FilmMoment(int what, float t, UrumiPose from, ref float top, ref float far)
            {
                const float dt = 1f / 60f;
                _now += dt;
                _animator.Update(dt);
                UrumiPose p =
                    what < 0 ? _last
                    : what == 3 ? UrumiForm.Whirl(t * UrumiForm.Best.Rate)
                    : UrumiForm.Stroke(what, t);
                if (what >= 0)
                {
                    p = UrumiPose.Blend(from, p, Mathf.SmoothStep(0f, 1f, t / 0.12f));
                }
                else
                {
                    p.Turn = 0f;
                    p.Lift = 0f;
                }
                _last = p;
                _much = Mathf.MoveTowards(_much, what >= 0 ? 1f : 0f, dt / (what >= 0 ? 0.10f : 0.45f));
                _person.transform.SetPositionAndRotation(Vector3.up * p.Lift, Quaternion.Euler(0f, p.Turn, 0f));
                BladeGrip grip = _rig.Pose(p, Mathf.SmoothStep(0f, 1f, _much), dt);
                if (!_begun)
                {
                    _rig.Own(_blade.Posts);
                    _blade.Begin(grip);
                    _begun = true;
                }
                _blade.Posts.Clear();
                _rig.Own(_blade.Posts);
                _blade.Move(grip, dt, before => _look.Remember(_blade, _now, before));
                top = Mathf.Max(top, _blade.TipSpeed);
                far = Mathf.Max(far, Vector3.Distance(_blade.At[SteelRibbon.Nodes - 1].ToEngine(), _person.transform.position));
                float length = 0f;
                for (int i = 1; i < SteelRibbon.Nodes; i++)
                {
                    length += (_blade.At[i] - _blade.At[i - 1]).Length();
                }

                _worst = Mathf.Max(_worst, Mathf.Abs(length - SteelRibbon.Length));
                if (_shot++ % 2 == 1)
                {
                    return;
                }

                GameObject frozen = CharacterPreview.Freeze(_person);
                _eye.transform.position = new Vector3(2.4f, 1.75f, 4.3f);
                _eye.transform.LookAt(new Vector3(0f, 1.05f, 0.2f));
                _look.Draw(_blade, _eye.transform.position, new Color(0.95f, 0.97f, 1f));
                _eye.Render();
                RenderTexture.active = _target;
                _frame.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                RenderTexture.active = null;
                File.WriteAllBytes($"{_folder}/{_n++:0000}.jpg", _frame.EncodeToJPG(90));
                Object.DestroyImmediate(frozen);
            }
        }
    }
}
