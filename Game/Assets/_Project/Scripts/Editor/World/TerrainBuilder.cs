using Idukki.Editor.Art;
using Idukki.Planning;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Idukki.Editor.World
{
    /// <summary>Import step: turns the shaped ground into a Unity terrain and paints it with four ground layers.</summary>
    public static class TerrainBuilder
    {
        public static Terrain Create(WorldBuild build)
        {
            // The tile's own part of the window, over its own range of heights so that a step of the height map is under a centimetre.
            int cells = Mathf.RoundToInt(build.Core.width / build.Ground.Cx);
            int from = Mathf.RoundToInt(build.Core.x / build.Ground.Cx);
            int res = cells + 1;
            var own = new float[res, res];
            float low = float.MaxValue;
            float high = float.MinValue;
            for (int z = 0; z < res; z++)
            {
                for (int x = 0; x < res; x++)
                {
                    float h = own[z, x] = build.Ground.H[z + from, x + from];
                    low = Mathf.Min(low, h);
                    high = Mathf.Max(high, h);
                }
            }

            low = Mathf.Floor(low) - 1f;
            high = Mathf.Ceil(high) + 1f;
            for (int z = 0; z < res; z++)
            {
                for (int x = 0; x < res; x++)
                {
                    own[z, x] -= low;
                }
            }

            TerrainData data = CreateData(
                "Tiles/Terrain_" + build.SceneName,
                own,
                new Vector3(build.Core.width, high - low, build.Core.height),
                cells
            );
            Dam gorge = Gorge(build);
            data.terrainLayers = new[]
            {
                Layer("TL_LeafLitter", "LeafLitter", 2.1f, new Color(1.45f, 1.6f, 1.9f)),
                gorge != null
                    ? Layer("TL_RockFace", "RockFace", 15f, new Color(0.58f, 0.60f, 0.61f))
                    : Layer("TL_MudSeedlings", "MudSeedlings", 2.7f, new Color(0.95f, 1.0f, 1.1f)),
                Layer("TL_GrassGround", "GrassGround", 3.3f, new Color(0.52f, 0.68f, 0.46f)),
                Layer("TL_Laterite", "Laterite", 3.0f, new Color(1.15f, 1.38f, 1.36f)),
            };
            build.Terrain = data;
            Paint(build, from, gorge);

            Material material = LayeredMaterial("M_Terrain_Ground");
            GameObject go = Terrain.CreateTerrainGameObject(data);
            go.name = "Terrain";
            go.transform.position = new Vector3(build.Core.x, low, build.Core.y);
            go.isStatic = true;
            Terrain terrain = SetTerrain(material, go);
            return terrain;
        }

        static Terrain SetTerrain(Material material, GameObject go)
        {
            var terrain = go.GetComponent<Terrain>();
            terrain.materialTemplate = material;
            terrain.drawInstanced = true;
            terrain.heightmapPixelError = 4;
            terrain.basemapDistance = 350;
            terrain.shadowCastingMode = ShadowCastingMode.On;
            terrain.treeDistance = 5000;
            terrain.treeCrossFadeLength = 0;
            terrain.detailObjectDistance = 85;
            terrain.detailObjectDensity = 1f;
            return terrain;
        }

        /// <summary>A terrain asset with the given heights (in metres above its base) and size.</summary>
        public static TerrainData CreateData(string name, float[,] heights, Vector3 size, int paintResolution)
        {
            int res = heights.GetLength(0);
            var data = new TerrainData { heightmapResolution = res };
            data.size = size;
            data.alphamapResolution = paintResolution;
            data.baseMapResolution = res > 600 ? 512 : 64;
            AssetDatabase.CreateAsset(data, WorldBuild.Gen + "/" + name + ".asset");
            var fractions = new float[res, res];
            for (int z = 0; z < res; z++)
            {
                for (int x = 0; x < res; x++)
                {
                    fractions[z, x] = Mathf.Clamp01(heights[z, x] / size.y);
                }
            }

            data.SetHeights(0, 0, fractions);
            return data;
        }

        public static TerrainLayer Layer(string name, string set, float tile, Color tint)
        {
            var made = AssetDatabase.LoadAssetAtPath<TerrainLayer>(WorldBuild.Gen + "/" + name + ".terrainlayer");
            if (made)
            {
                return made; // shared by all tiles
            }

            string textures = MaterialLibrary.PolyHaven + set + "/T_" + set;
            var layer = new TerrainLayer
            {
                diffuseTexture = MaterialLibrary.Load<Texture2D>(textures + "_Albedo.jpg"),
                normalMapTexture = MaterialLibrary.Load<Texture2D>(textures + "_Normal.jpg"),
                maskMapTexture = MaterialLibrary.Load<Texture2D>(textures + "_Mask.png"),
                tileSize = new Vector2(tile, tile),
                normalScale = 1f,
                diffuseRemapMax = new Vector4(tint.r, tint.g, tint.b, 1f),
            };
            AssetDatabase.CreateAsset(layer, WorldBuild.Gen + "/" + name + ".terrainlayer");
            return layer;
        }

        public static Material LayeredMaterial(string name)
        {
            var made = AssetDatabase.LoadAssetAtPath<Material>(WorldBuild.Gen + "/" + name + ".mat");
            if (made)
            {
                return made;
            }

            var material = new Material(Shader.Find("Universal Render Pipeline/Terrain/Lit"));
            material.SetFloat("_EnableHeightBlend", 1f);
            material.EnableKeyword("_TERRAIN_BLEND_HEIGHT");
            material.SetFloat("_HeightTransition", 0.18f);
            material.SetFloat("_EnableInstancedPerPixelNormal", 1f);
            material.enableInstancing = true;
            AssetDatabase.CreateAsset(material, WorldBuild.Gen + "/" + name + ".mat");
            return material;
        }

        /// <summary>The build leaves out the shader for a fifth ground layer (Build/ShaderStripping), so no terrain may have one.</summary>
        public static void RequireAllowedLayerCount()
        {
            const int Most = Build.ShaderStripping.MaxTerrainLayers;
            foreach (Terrain terrain in Terrain.activeTerrains)
            {
                int layers = terrain.terrainData.terrainLayers.Length;
                if (layers <= Most)
                {
                    continue;
                }

                throw new System.InvalidOperationException(
                    $"{terrain.name} has {layers} ground layers; the limit is {Most}. "
                        + "Raise it in ShaderStripping and stop stripping the terrain Add Pass first."
                );
            }
        }

        /// <summary>Two scales of noise mixed, 0 to 1.</summary>
        public static float Noise(float wx, float wz, float scale, float seed) =>
            (
                Mathf.PerlinNoise(wx / scale + seed, wz / scale + seed * 1.7f) * 0.6f
                + Mathf.PerlinNoise(wx / (scale * 0.37f) + seed * 2.3f, wz / (scale * 0.37f) + seed) * 0.4f
            );

        /// <summary>0 up to <paramref name="from"/>, 1 from <paramref name="to"/>, eased between.</summary>
        static float Rise(float from, float to, float value) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, value));

        /// <summary>1 up to <paramref name="from"/>, 0 from <paramref name="to"/>, eased between.</summary>
        static float Fade(float from, float to, float value) => Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(from, to, value));

        /// <summary>
        /// Layers: 0 leaf litter, 1 wet earth with seedlings, 2 grass, 3 laterite (road verges, cut slopes, yards, very steep ground).
        /// Under trees the ground is litter broken by patches of seedlings and grass; open land is mostly grass. Mixing by noise at several
        /// scales is what stops a tiled texture from reading as rows on a hillside.
        /// </summary>
        static void Paint(WorldBuild build, int from, Dam gorge)
        {
            HeightField ground = build.Ground;
            int n = build.Terrain.alphamapResolution;
            var weights = new float[n, n, 4];
            Strips.Rows(n, j => PaintRow(n, from, j, ground, build, gorge, weights));
            build.Terrain.SetAlphamaps(0, 0, weights);
            foreach (Texture2D painted in build.Terrain.alphamapTextures)
            {
                // A phone's chip does not read a computer's kind (P-0084): Android unpacked it to four times the size, an iPhone build stopped.
                TextureFormat packed = Build.PhoneTextures.ForAPhone ? TextureFormat.ASTC_5x5 : TextureFormat.BC7;
                EditorUtility.CompressTexture(painted, packed, TextureCompressionQuality.Normal);
                EditorUtility.SetDirty(painted);
            } // a quarter of the size; World/Ground and Audio/NatureSound still read it
            EditorUtility.SetDirty(build.Terrain);
        }

        static void PaintRow(int n, int from, int j, HeightField ground, WorldBuild build, Dam gorge, float[,,] weights)
        {
            for (int i = 0; i < n; i++)
            {
                int x = i + from;
                int z = j + from;
                float wx = x * ground.Cx + build.Shift.x + 700f;
                float wz = z * ground.Cz + build.Shift.y + 700f; // noise by the place in the world, so it runs on across a seam
                float earth = BareEarth(build, z, x, wx, wz);
                float bank = WetBank(build.Water, z, x, wx, wz);
                float open = WorldBuild.Openness(build.CoverAt(new Vector2(x * ground.Cx, z * ground.Cz)));

                float grass = Mathf.Clamp01(
                    Mathf.Max(open * 0.85f, SunlitVerge(build.Road, z, x) * 0.8f)
                        + Mathf.SmoothStep(0.56f, 0.74f, Noise(wx, wz, 31f, 5f)) * 0.75f
                        + (Noise(wx, wz, 5.5f, 23f) - 0.5f) * 0.5f
                );
                float seedlings =
                    Mathf.Clamp01(Mathf.SmoothStep(0.40f, 0.62f, Noise(wx, wz, 14f, 37f)) * 0.9f + (Noise(wx, wz, 4.2f, 71f) - 0.5f) * 0.6f)
                    * (1f - grass);
                grass *= 1f - bank;
                seedlings = Mathf.Clamp01(seedlings * (1f - bank) + bank * 0.92f);

                float rock = 0f;
                RockUnderTheArch(ground, build, gorge, x, z, wx, wz, ref earth, ref grass, ref seedlings, ref rock);
                if (build.Water.Reaches(z, x))
                {
                    earth = Mathf.Max(
                        earth,
                        Fade(
                            build.Water.Flat[z, x] + 1.2f,
                            build.Water.Flat[z, x] + 2.8f + Noise(wx, wz, 5f, 17f),
                            build.Water.Distance[z, x]
                        ) * (0.72f + 0.28f * Noise(wx, wz, 3.5f, 83f))
                    ); // sand and gravel under water
                }

                float rest = 1f - earth;
                weights[j, i, 0] = rest * (1f - grass - seedlings);
                weights[j, i, 1] = rest * seedlings;
                weights[j, i, 2] = rest * grass;
                weights[j, i, 3] = earth;
            }
        }

        static void RockUnderTheArch(
            HeightField ground,
            WorldBuild build,
            Dam gorge,
            int x,
            int z,
            float wx,
            float wz,
            ref float earth,
            ref float grass,
            ref float seedlings,
            ref float rock
        )
        {
            if (gorge != null)
            {
                // Bare gneiss under the arch: steep ground is stone, with grass on its ledges. The seedlings give up their layer to it here.
                gorge.Place(new Vector2(x * ground.Cx, z * ground.Cz) + build.Shift, out float along, out float down);
                float near = Fade(
                    170f,
                    330f,
                    Mathf.Max(Mathf.Abs(along - gorge.Length * 0.5f) - gorge.Length * 0.5f, Mathf.Abs(down - 60f))
                );
                float floor =
                    Fade(gorge.toe + 70f, gorge.toe + 150f, down)
                    * Rise(-20f, -4f, down)
                    * Fade(8f, 50f, Mathf.Abs(along - gorge.Length * 0.5f) - gorge.Length * 0.5f);
                rock =
                    near
                    * Mathf.Max(
                        Rise(24f, 36f, ground.SlopeDegrees(x, z) + (Noise(wx, wz, 17f, 13f) - 0.5f) * 26f),
                        floor * 0.95f * Rise(0.30f, 0.46f, Noise(wx, wz, 23f, 29f))
                    );
                grass = Mathf.Clamp01(grass + seedlings * 0.55f);
                seedlings = rock;
                grass *= 1f - rock;
                earth *= 1f - rock;
            }
        }

        /// <summary>The arch dam whose gorge reaches into this square, if there is one.</summary>
        static Dam Gorge(WorldBuild build)
        {
            if (build.Plan.Region.dams == null)
            {
                return null;
            }

            foreach (Dam dam in build.Plan.Region.dams)
            {
                if (dam.kind != "arch")
                {
                    continue;
                }

                Vector2 at = build.Local(dam.Point(dam.Length * 0.5f, 0f));
                Rect c = build.Core;
                if (at.x > c.xMin - 500f && at.x < c.xMax + 500f && at.y > c.yMin - 500f && at.y < c.yMax + 500f)
                {
                    return dam;
                }
            }
            return null;
        }

        /// <summary>How much of the ground here is bare laterite.</summary>
        static float BareEarth(WorldBuild build, int z, int x, float wx, float wz)
        {
            Zones road = build.Road;
            Zones pad = build.Pad;
            float earth = 0f;
            if (road.Reaches(z, x))
            {
                // not a ruled stripe; past the foot of the shoulder
                float raggedEdge = road.Flat[z, x] + 0.7f + 1.5f * Mathf.PerlinNoise(wx / 5f + 41f, wz / 5f + 3f);
                earth = Fade(road.Flat[z, x] + 0.2f, raggedEdge, road.Distance[z, x]);
                float cutOrFilled = Mathf.Abs(build.Untouched[z, x] - build.Ground.H[z, x]);
                earth = Mathf.Max(earth, 0.9f * Rise(0.7f, 2.2f, cutOrFilled));
            }
            if (pad.Reaches(z, x))
            {
                earth = Mathf.Max(earth, 0.8f * Fade(pad.Flat[z, x], pad.Flat[z, x] + 2.5f, pad.Distance[z, x]));
            }

            float steepness = build.Ground.SlopeDegrees(x, z) + (Noise(wx, wz, 9f, 61f) - 0.5f) * 10f;
            // A steep bank is not bare all over: moss and seedlings hold wherever the rain does not run.
            float runs = Mathf.Lerp(0.35f, 1f, Rise(0.38f, 0.62f, Noise(wx, wz, 5f, 71f) * 0.6f + Noise(wx, wz, 1.7f, 23f) * 0.4f));
            return Mathf.Max(earth, 0.85f * Rise(43f, 56f, steepness) * runs);
        }

        /// <summary>Sunlit roadsides grow grass.</summary>
        static float SunlitVerge(Zones road, int z, int x) =>
            road.Reaches(z, x) ? Fade(road.Flat[z, x] + 2f, road.Flat[z, x] + 9f, road.Distance[z, x]) : 0f;

        /// <summary>Stream beds and banks are wet earth, not lawn.</summary>
        static float WetBank(Zones water, int z, int x, float wx, float wz) =>
            water.Reaches(z, x)
                ? Fade(water.Flat[z, x] + 2.4f, water.Flat[z, x] + 4.2f + 3.5f * Noise(wx, wz, 6f, 47f), water.Distance[z, x])
                : 0f;
    }
}
