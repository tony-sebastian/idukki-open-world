using System.Runtime.InteropServices;
using OpenWorld.Rules.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace OpenWorld.World
{
    /// <summary>Falling rain round the one who looks: a sheet of streaks that the shader (IdukkiRain) lets fall, and drops that jump up from the
    /// ground.</summary>
    sealed class RainStreaks
    {
        const int Drops = 5200;
        const float StartsAgain = 600f; // seconds: a number that grows for ever loses its fine steps
        const float SplashesWithin = 9f;

        static readonly int Fall = Shader.PropertyToID("_RainFall");
        static readonly int How = Shader.PropertyToID("_RainHow");
        static readonly int Box = Shader.PropertyToID("_RainShelter");
        static readonly int BoxSize = Shader.PropertyToID("_RainShelterSize");

        readonly Material _rain;
        readonly Mesh _mesh = Streaks();
        float _fell;

        public RainStreaks(Material rain)
        {
            _rain = rain;
        }

        public void Forget() => Object.Destroy(_mesh);

        /// <param name="level">The graphics level: fewer streaks and no drops on the lowest.</param>
        public void Draw(Transform eye, float rain, Shelter shelter, int level, float dt)
        {
            float gust = Mathf.PerlinNoise(Time.time * 0.13f, 4.2f) - 0.4f;
            _fell = Mathf.Repeat(_fell + dt, StartsAgain);
            _rain.SetVector(Fall, new Vector4(gust * 3.2f, -RainFall.Speed(rain), gust * 1.4f, _fell));
            float wide = Mathf.Lerp(0.0055f, 0.0075f, rain);
            float solid = Mathf.Lerp(0.42f, 0.60f, rain);
            _rain.SetVector(How, new Vector4(RainFall.Share(rain, level), Mathf.Lerp(0.05f, 0.075f, rain), wide, solid));
            _rain.SetVector(BoxSize, shelter.Half);
            Place(shelter);
            var round = new Bounds(eye.position, Vector3.one * 40f);
            var how = new RenderParams(_rain)
            {
                worldBounds = round,
                shadowCastingMode = ShadowCastingMode.Off,
                receiveShadows = false,
            };
            Graphics.RenderMesh(how, _mesh, 0, Matrix4x4.identity);
            int splashes = shelter.There || level == 0 ? 0 : RainFall.Splashes(rain);
            for (int i = 0; i < splashes; i++)
            {
                Splash(eye);
            }
        }

        /// <summary>The box without rain, where it is in this very picture.</summary>
        public void Place(Shelter shelter)
        {
            shelter.Follow();
            _rain.SetMatrix(Box, shelter.Frame);
        }

        static void Splash(Transform eye)
        {
            Vector2 aside = Random.insideUnitCircle * SplashesWithin;
            Vector3 from = eye.position + eye.forward * 5f + new Vector3(aside.x, 6f, aside.y);
            bool ground =
                Physics.Raycast(from, Vector3.down, out RaycastHit hit, 20f, ~0, QueryTriggerInteraction.Ignore) && hit.normal.y >= 0.5f;
            if (ground)
            {
                WaterEffects.Drop(hit.point);
            }
        }

        // Each streak is four corners that share four numbers of chance; the shader does the rest.
        static Mesh Streaks()
        {
            var dice = new System.Random(7);
            float Any() => (float)dice.NextDouble();
            var corners = new Corner[Drops * 4];
            var faces = new int[Drops * 6];
            for (int i = 0; i < Drops; i++)
            {
                var chance = new Vector4(Any(), Any(), Any(), Any());
                for (int k = 0; k < 4; k++)
                {
                    corners[i * 4 + k] = new Corner { Chance = chance, Where = new Vector2(k & 1, k >> 1) };
                }

                int v = i * 4;
                new[] { v, v + 2, v + 1, v + 1, v + 2, v + 3 }.CopyTo(faces, i * 6);
            }

            var mesh = new Mesh { name = "Rain", hideFlags = HideFlags.HideAndDontSave };
            mesh.SetVertexBufferParams(
                corners.Length,
                new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 4),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 2)
            );
            mesh.SetVertexBufferData(corners, 0, 0, corners.Length);
            mesh.SetIndexBufferParams(faces.Length, IndexFormat.UInt32);
            mesh.SetIndexBufferData(faces, 0, 0, faces.Length);
            mesh.subMeshCount = 1;
            mesh.SetSubMesh(0, new SubMeshDescriptor(0, faces.Length), MeshUpdateFlags.DontRecalculateBounds);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 1000f);
            return mesh;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct Corner
        {
            public Vector4 Chance;
            public Vector2 Where;
        }
    }
}
