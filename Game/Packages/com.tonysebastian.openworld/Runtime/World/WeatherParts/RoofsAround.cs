using System;
using OpenWorld.Rules.World;
using Unity.Collections;
using Unity.Jobs;
using UnityEngine;

namespace OpenWorld.World
{
    /// <summary>
    /// Looks straight down round the player and hands the shaders the height of what lies overhead (Art/Shaders/IdukkiWet.hlsl). The looking is done beside
    /// the game, the reading a few rows a picture, so that no picture takes longer for it.
    /// </summary>
    sealed class RoofsAround : IDisposable
    {
        const int All = RoofMap.Side * RoofMap.Side;

        static readonly int MapId = Shader.PropertyToID("_IdukkiRoofs");
        static readonly int AtId = Shader.PropertyToID("_IdukkiRoofsAt");

        static readonly RaycastHit[] s_over = new RaycastHit[8];

        readonly Texture2D _map = new Texture2D(RoofMap.Side, RoofMap.Side, TextureFormat.RHalf, false, true)
        {
            name = "Roofs Around",
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.HideAndDontSave,
        };

        readonly ushort[] _heights = new ushort[All];
        NativeArray<RaycastCommand> _looks = new NativeArray<RaycastCommand>(All, Allocator.Persistent);
        NativeArray<RaycastHit> _hits = new NativeArray<RaycastHit>(All, Allocator.Persistent);
        JobHandle _looking;
        Vector3 _from;
        float _since = float.MaxValue;
        int _row = -1; // the next to be read; -1: nothing is under way

        /// <summary>Whether the shaders have a map.</summary>
        public bool There { get; private set; }

        /// <param name="me">The one round whom it is looked.</param>
        public void Step(Vector3 me, float dt)
        {
            _since += dt;
            if (_row >= 0)
            {
                Read(RoofMap.RowsToRead(Time.unscaledDeltaTime)); // the game's own clock never says more than a tenth of a second
            }
            else if (RoofMap.IsStale(Flat(me - _from), _since))
            {
                Look(me);
            }
        }

        /// <summary>Whether something over this place keeps the rain off: a roof, an awning, a vehicle that stands; not a tree, and nobody's head.</summary>
        public static bool IsOver(Vector3 head)
        {
            int n = Physics.RaycastNonAlloc(
                head,
                Vector3.up,
                s_over,
                RoofMap.LooksFrom,
                Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore
            );
            for (int i = 0; i < n; i++)
            {
                Collider it = s_over[i].collider;
                if (it is not TerrainCollider && KeepsOff(it))
                {
                    return true;
                }
            }

            return false;
        }

        public void Dispose()
        {
            _looking.Complete();
            _looks.Dispose();
            _hits.Dispose();
            Shader.SetGlobalVector(AtId, Vector4.zero);
            UnityEngine.Object.Destroy(_map);
        }

        static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;

        void Look(Vector3 me)
        {
            _from = me;
            _since = 0f;
            _row = 0;
            var what = new QueryParameters(Physics.DefaultRaycastLayers, false, QueryTriggerInteraction.Ignore, false);
            float west = RoofMap.Begins(me.x);
            float south = RoofMap.Begins(me.z);
            for (int i = 0; i < All; i++)
            {
                var at = new Vector3(
                    RoofMap.Middle(west, i % RoofMap.Side),
                    me.y + RoofMap.LooksFrom,
                    RoofMap.Middle(south, i / RoofMap.Side)
                );
                _looks[i] = new RaycastCommand(at, Vector3.down, what, RoofMap.LooksFrom * 2f);
            }

            _looking = RaycastCommand.ScheduleBatch(_looks, _hits, 128, 1);
            JobHandle.ScheduleBatchedJobs();
        }

        void Read(int rows)
        {
            _looking.Complete();
            for (int i = _row * RoofMap.Side; i < Mathf.Min(_row + rows, RoofMap.Side) * RoofMap.Side; i++)
            {
                _heights[i] = Mathf.FloatToHalf(Overhead(_hits[i]));
            }

            _row += rows;
            if (_row < RoofMap.Side)
            {
                return;
            }

            _row = -1;
            _map.SetPixelData(_heights, 0);
            _map.Apply(false);
            There = true;
            Shader.SetGlobalTexture(MapId, _map);
            Shader.SetGlobalVector(AtId, new Vector4(RoofMap.Begins(_from.x), RoofMap.Begins(_from.z), 1f / RoofMap.Wide, _from.y));
        }

        // Metres over him: of what keeps the rain off, or else of the ground there (a tree, a passer-by and a passing jeep stand on it).
        float Overhead(RaycastHit hit)
        {
            Collider it = hit.collider;
            if (!it)
            {
                return -RoofMap.LooksFrom;
            }

            return (KeepsOff(it) ? hit.point.y : it.bounds.min.y) - _from.y;
        }

        static bool KeepsOff(Collider it)
        {
            Rigidbody body = it.attachedRigidbody;
            return RoofMap.KeepsRainOff(it is CapsuleCollider or CharacterController, body ? body.linearVelocity.magnitude : 0f);
        }
    }
}
