using System.Collections.Generic;
using OpenWorld.Rules.Water;
using OpenWorld.World;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace OpenWorld.Rendering
{
    /// <summary>
    /// Rings on the water from everything that stirs it: steps, swimmers, the crocodile, wheels. The graphics card works them out in a small picture of heights
    /// round him (<see cref="RingField"/> has the numbers), which drifts with the current; OpenWorld/Water bends its light by it. Asleep while nothing stirs.
    /// </summary>
    public sealed partial class WaterRings : MonoBehaviour
    {
        static readonly int Picture = Shader.PropertyToID("_WorldRings");
        static readonly int At = Shader.PropertyToID("_WorldRingsAt");
        static readonly int Numbers = Shader.PropertyToID("_RingNumbers");
        static readonly int Shift = Shader.PropertyToID("_RingShift");
        static readonly int Stirs = Shader.PropertyToID("_RingStirs");

        [AutoStaticsCleanup]
        static readonly Queue<Vector4> s_stirs = new Queue<Vector4>(); // where (x, z), how wide, how deep

        [SerializeField]
        Shader _shader;

        readonly Vector4[] _now = new Vector4[RingField.StirsAStep];
        Material _sum;
        RenderTexture _heights;
        RenderTexture _next;
        Vector2 _corner;
        Vector2 _drift;
        float _owed;
        float _since = float.MaxValue;

        /// <summary>Whether this level of the picture has rings.</summary>
        [AutoStaticsCleanup]
        public static bool On { get; set; } = true;

        /// <summary>Whether rings are on the water now.</summary>
        public bool Alive => RingField.IsAlive(_since);

        /// <summary>The picture of heights, for tests.</summary>
        public RenderTexture Heights => _heights;

        public void Configure(Shader shader) => _shader = shader;

        /// <summary>Something presses on the water there. Strength 0 (a step) to 1 (a jeep at speed).</summary>
        public static void Stir(Vector3 at, float strength)
        {
            if (On && s_stirs.Count < RingField.StirsAStep * 4)
            {
                s_stirs.Enqueue(new Vector4(at.x, at.z, RingField.Breadth(strength), RingField.Depth(strength)));
            }
        }

        void OnEnable() => WaterEffects.Stirred += Stir;

        void OnDisable()
        {
            WaterEffects.Stirred -= Stir;
            Shader.SetGlobalVector(At, Vector4.zero);
            Release();
        }

        void Update()
        {
            Camera eye = Camera.main;
            _since += Time.deltaTime;
            if (s_stirs.Count > 0 && eye)
            {
                Wake(eye.transform.position);
            }

            if (!eye || !On || !Alive)
            {
                Shader.SetGlobalVector(At, Vector4.zero);
                Release();
                return;
            }

            _corner += _drift * Time.deltaTime;
            Vector2 gone = Flat(eye.transform.position) - _corner - Vector2.one * (RingField.Wide / 2f);
            var moves = new Vector2Int(RingField.MovesBy(gone.x), RingField.MovesBy(gone.y));
            for (int due = RingField.StepsDue(ref _owed, Time.deltaTime); due > 0; due--)
            {
                StepOn(moves);
                moves = Vector2Int.zero;
            }

            Shader.SetGlobalTexture(Picture, _heights);
            Shader.SetGlobalVector(At, new Vector4(_corner.x, _corner.y, 1f / RingField.Wide, RingField.Square));
        }

        static Vector2 Flat(Vector3 v) => new Vector2(v.x, v.z);

        void Wake(Vector3 me)
        {
            if (!_heights)
            {
                _sum = new Material(_shader) { hideFlags = HideFlags.HideAndDontSave };
                _heights = Sheet();
                _next = Sheet();
                _corner = Flat(me) - Vector2.one * (RingField.Wide / 2f);
            }

            Vector4 first = s_stirs.Peek();
            _drift = WaterMap.Find(new Vector3(first.x, me.y, first.y), out Water water) ? Flat(water.Flow) : Vector2.zero;
            _since = 0f;
        }

        static RenderTexture Sheet()
        {
            var sheet = new RenderTexture(RingField.Side, RingField.Side, 0, RenderTextureFormat.RGHalf, RenderTextureReadWrite.Linear)
            {
                name = "Water rings",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
            };
            sheet.Create();
            RenderTexture before = RenderTexture.active;
            RenderTexture.active = sheet;
            GL.Clear(false, true, Color.clear);
            RenderTexture.active = before;
            return sheet;
        }

        void StepOn(Vector2Int moves)
        {
            _corner += (Vector2)moves * RingField.Square;
            for (int i = 0; i < _now.Length; i++)
            {
                bool there = s_stirs.TryDequeue(out Vector4 stir);
                _now[i] = there
                    ? new Vector4(
                        (stir.x - _corner.x) / RingField.Wide,
                        (stir.y - _corner.y) / RingField.Wide,
                        stir.z / RingField.Wide,
                        stir.w
                    )
                    : new Vector4(-99f, -99f, 1f, 0f); // nobody: far outside the net
            }

            _sum.SetVector(Numbers, new Vector4(RingField.Pull, RingField.KeepsSpeed, RingField.KeepsHeight, 1f / RingField.Side));
            Vector2 shift = (Vector2)moves / RingField.Side;
            _sum.SetVector(Shift, new Vector4(shift.x, shift.y, RingField.Presses));
            _sum.SetVectorArray(Stirs, _now);
            Graphics.Blit(_heights, _next, _sum);
            (_heights, _next) = (_next, _heights);
        }

        void Release()
        {
            _since = float.MaxValue; // put away is at rest: switched on again, the rings begin anew with the next stir (P-0095)
            if (!_heights)
            {
                return;
            }

            s_stirs.Clear();
            Destroy(_heights);
            Destroy(_next);
            Destroy(_sum);
            _heights = null;
        }
    }
}
