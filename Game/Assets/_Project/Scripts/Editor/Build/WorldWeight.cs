using System.Collections.Generic;
using System.Linq;
using System.Text;
using Idukki.Editor.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using StringComparison = System.StringComparison;

namespace Idukki.Editor.Build
{
    /// <summary>What the imported world weighs, by kind of thing: points, triangles and bytes of every mesh of the squares, and what the ground of a square is
    /// made of. Printed as IDUKKI_WEIGHT lines, for before and after a change.</summary>
    public static class WorldWeight
    {
        // How a number is kept, in one letter: whole, half or less.
        static string Letter(VertexAttributeFormat format) =>
            format switch
            {
                VertexAttributeFormat.Float32 => "f",
                VertexAttributeFormat.Float16 => "h",
                _ => "b",
            };

        public static void Print()
        {
            var kinds = new Dictionary<string, (long points, long bytes, long bones, int count, long unused)>();
            string dir = WorldBuild.Gen + "/Tiles";
            foreach (string guid in AssetDatabase.FindAssets("", new[] { dir }).Distinct())
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!path.EndsWith(".asset", StringComparison.Ordinal))
                {
                    continue;
                }

                foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(path))
                {
                    if (o is TerrainData t)
                    {
                        if (t.name.Contains("Far"))
                        {
                            continue;
                        }

                        var text = new StringBuilder(
                            $"IDUKKI_WEIGHT ground {t.name}: heights {t.heightmapResolution}, layers {t.alphamapLayers} at {t.alphamapResolution}, "
                                + $"grass {t.detailPrototypes.Length} kinds at {t.detailResolution}, trees {t.treeInstanceCount}, holes {t.holesResolution};"
                        );
                        foreach (Texture2D x in t.alphamapTextures)
                        {
                            text.Append($" {x.width}x{x.height} {x.format} {x.mipmapCount} steps");
                        }

                        Debug.Log(text);
                        continue;
                    }
                    if (o is not Mesh m)
                    {
                        continue;
                    }

                    string kind = System.Text.RegularExpressions.Regex.Replace(m.name, "[-_ 0-9.,()]+", " ").Trim();
                    long triangles = 0;
                    for (int i = 0; i < m.subMeshCount; i++)
                    {
                        triangles += m.GetIndexCount(i);
                    }

                    int stride = 0;
                    for (int i = 0; i < m.vertexBufferCount; i++)
                    {
                        stride += m.GetVertexBufferStride(i);
                    }

                    kind +=
                        " ["
                        + string.Join(
                            " ",
                            m.GetVertexAttributes()
                                .Select(a => a.attribute.ToString().Replace("TexCoord", "UV") + a.dimension + Letter(a.format))
                        )
                        + "]";
                    long bytes = (long)m.vertexCount * stride + triangles * (m.indexFormat == IndexFormat.UInt16 ? 2 : 4);
                    long wide = m.indexFormat == IndexFormat.UInt32 && m.vertexCount < 65000 ? triangles * 2 : 0;
                    kinds.TryGetValue(kind, out var k);
                    kinds[kind] = (k.points + m.vertexCount, k.bytes + bytes, k.bones + triangles / 3, k.count + 1, k.unused + wide);
                }
            }
            long all = kinds.Values.Sum(k => k.bytes);
            Debug.Log($"IDUKKI_WEIGHT meshes together {all / 1048576f:0.0} MB in {kinds.Values.Sum(k => k.count)} pieces");
            foreach (var k in kinds.OrderByDescending(k => k.Value.bytes).Take(40))
            {
                Debug.Log(
                    $"IDUKKI_WEIGHT {k.Value.bytes / 1048576f, 7:0.0} MB {k.Value.points, 9} points {k.Value.bones, 9} triangles "
                        + $"{k.Value.count, 6} pieces, wide lists {k.Value.unused / 1048576f:0.0} MB: {k.Key}"
                );
            }
        }
    }
}
