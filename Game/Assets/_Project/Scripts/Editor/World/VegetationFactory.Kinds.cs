using System.Collections.Generic;
using Idukki.Editor.Art;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Idukki.Editor.World
{
    public static partial class VegetationFactory
    {
        sealed class Kinds
        {
            readonly string _gen;
            Material _bark;
            Material _grey;
            Material _pale;
            Material _palmBark;
            Material _culm;
            Material _leaf;

            public Kinds(string gen)
            {
                _gen = gen;
            }

            public List<Prototype> Run()
            {
                MakeBarks();
                return MakeKinds();
            }

            void MakeBarks()
            {
                if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                {
                    throw new System.InvalidOperationException(
                        "The pictures of far trees are taken during import, so the importer needs a graphics device. "
                            + "Do not pass -nographics (see docs/BUILD.md)."
                    );
                }

                AssetDatabase.CreateFolder(_gen, "Vegetation");
                _bark = Bark("Brown", "BarkBrown", new Color(0.80f, 0.74f, 0.68f));
                _grey = Bark("Grey", "BarkBrown", new Color(1.05f, 1.04f, 0.98f));
                _pale = Bark("Pale", "BarkBrown", new Color(1.65f, 1.55f, 1.38f));
                _palmBark = Bark("Palm", "BarkPalm", new Color(0.85f, 0.82f, 0.76f));
                _culm = Bark("Bamboo", null, new Color(0.30f, 0.36f, 0.12f));
                // Every tree has its leaves on one sheet and so one material: Tools/blender/make_leaf_sheet.py, make_trees.py.
                _leaf = MaterialLibrary.Foliage(
                    "M_Leaves_Idukki",
                    MaterialLibrary.Load<Texture2D>(Textures + "T_Leaves_Idukki_Albedo.png"),
                    Color.white
                );

                // UVs on trunks are 0..1 style from Blender, so bark materials use a plain tiling instead of metres.
                foreach (Material m in new[] { _bark, _grey, _pale, _palmBark })
                {
                    m.SetTextureScale("_BaseMap", new Vector2(1f, 1f));
                }
            }

            List<Prototype> Shrubs() =>
                new()
                {
                    Make(
                        _gen,
                        "Shrub_Cardamom_A",
                        _bark,
                        Garden("Cardamom", "T_Cardamom", new Color(0.60f, 0.64f, 0.46f)),
                        0.20f,
                        0.018f,
                        0.018f,
                        0f,
                        false
                    ),
                    Make(_gen, "Shrub_Coffee_A", _bark, _leaf, 0.20f, 0.016f, 0.016f, 0f, false),
                    Make(_gen, "Shrub_Cocoa_A", _bark, _leaf, 0.24f, 0.014f, 0.014f, 0f, false),
                    Make(_gen, "Shrub_Tea_A", _bark, _leaf, 0.20f, 0.010f, 0.010f, 0f, false),
                    Make(_gen, "Plant_Cannabis_A", _culm, _leaf, 0.20f, 0.014f, 0.014f, 0f, false),
                    Make(
                        _gen,
                        "Plant_Banana_A",
                        Bark("Banana", null, new Color(0.36f, 0.42f, 0.16f)),
                        Garden("Banana", "T_Banana_Leaf"),
                        0.25f,
                        0.05f,
                        0.012f,
                        0f,
                        true
                    ),
                    Make(
                        _gen,
                        "Shrub_Bougainvillea_A",
                        _bark,
                        Garden("Bougainvillea", "T_Bougainvillea_Spray"),
                        0.22f,
                        0.012f,
                        0.012f,
                        0f,
                        false
                    ),
                    Make(_gen, "Shrub_Croton_A", _bark, Garden("Croton", "T_Croton_Fan"), 0.16f, 0.018f, 0.018f, 0f, false),
                };

            List<Prototype> MakeKinds()
            {
                var list = new List<Prototype>
                {
                    Make(_gen, "Tree_Jackfruit_A", _bark, _leaf, 0.30f, 0.10f, 0.004f, 0.30f, true),
                    Make(_gen, "Tree_Mango_A", _bark, _leaf, 0.30f, 0.10f, 0.004f, 0.32f, true),
                    Make(_gen, "Tree_Anjili_A", _grey, _leaf, 0.30f, 0.10f, 0.004f, 0.42f, true),
                    Make(_gen, "Tree_SilverOak_A", _bark, _leaf, 0.30f, 0.10f, 0.004f, 0.26f, true),
                    Make(_gen, "Tree_Murikku_A", _grey, _leaf, 0.30f, 0.10f, 0.004f, 0.22f, true),
                    Make(_gen, "Tree_Karuna_A", _grey, _leaf, 0.30f, 0.10f, 0.004f, 0.24f, true),
                    Make(_gen, "Tree_RedCedar_A", _bark, _leaf, 0.30f, 0.10f, 0.004f, 0.34f, true),
                    Make(_gen, "Tree_Teak_A", _pale, _leaf, 0.30f, 0.10f, 0.004f, 0.24f, true),
                    Make(_gen, "Tree_Rubber_A", _grey, _leaf, 0.30f, 0.10f, 0.004f, 0.20f, true),
                    Make(_gen, "Tree_Eucalyptus_A", _pale, _leaf, 0.30f, 0.10f, 0.004f, 0.28f, true),
                    Make(_gen, "Tree_Coconut_A", _palmBark, _leaf, 0.30f, 0.10f, 0.004f, 0.20f, true),
                    Make(_gen, "Tree_Arecanut_A", _palmBark, _leaf, 0.30f, 0.10f, 0.004f, 0.12f, true),
                    Make(_gen, "Tree_Coconut_B", _palmBark, _leaf, 0.30f, 0.10f, 0.004f, 0.20f, true),
                    Make(_gen, "Tree_Arecanut_B", _palmBark, _leaf, 0.30f, 0.10f, 0.004f, 0.12f, true),
                    Make(_gen, "Tree_Fishtail_A", _palmBark, _leaf, 0.30f, 0.10f, 0.004f, 0.18f, true),
                    Make(_gen, "Tree_Bamboo_A", _culm, _leaf, 0.30f, 0.10f, 0.004f, 0.50f, true),
                    Make(_gen, "Tree_Gulmohar_A", _bark, _leaf, 0.30f, 0.10f, 0.004f, 0.28f, true),
                    Make(_gen, "Tree_Jacaranda_A", _bark, _leaf, 0.30f, 0.10f, 0.004f, 0.24f, true),
                    Make(_gen, "Tree_TulipTree_A", _grey, _leaf, 0.30f, 0.10f, 0.004f, 0.30f, true),
                    Make(_gen, "Tree_Konna_A", _bark, _leaf, 0.30f, 0.10f, 0.004f, 0.20f, true),
                };
                list.AddRange(Shrubs());
                return list;
            }

            static Material Bark(string name, string set, Color tint) => MaterialLibrary.Bark("M_Bark_" + name, set, tint);

            static Material Garden(string kind, string picture, Color? tint = null) =>
                MaterialLibrary.Foliage(
                    "M_Leaves_" + kind,
                    MaterialLibrary.Load<Texture2D>(Textures + picture + "_Albedo.png"),
                    tint ?? Color.white
                );
        }
    }
}
