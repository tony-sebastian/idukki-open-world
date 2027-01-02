using System.Collections.Generic;
using System.IO;
using System.Linq;
using Idukki.Editor.Art;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using StringComparison = System.StringComparison;

namespace Idukki.Editor.World
{
    public static partial class CharacterFactory
    {
        sealed partial class HumanWork
        {
            readonly string _gen;
            readonly string _who;
            GameObject _model;
            Avatar _avatar;
            AnimationClip _idle;
            AnimationClip _walk;
            AnimationClip _jog;
            AnimationClip _run;
            AnimationClip _drive;
            AnimatorController _controller;
            GameObject _person;
            Transform _hips;

            public Gait Gait { get; private set; }

            public HumanWork(string gen, string who)
            {
                _gen = gen;
                _who = who;
            }

            public GameObject Run()
            {
                MakeAnimator();
                DressTheSkin();
                CheckTheBody();
                return PutClothesOn();
            }

            void DressTheSkin()
            {
                _person = (GameObject)Object.Instantiate(_model);
                _person.name = "PF_Character_" + _who;
                var look = new Dictionary<string, (float smoothness, bool cutout)>
                {
                    ["Body"] = (0.26f, false),
                    ["Head"] = (0.26f, false),
                    ["Boxer"] = (0.06f, false),
                    ["Clothes"] = (0.08f, false),
                    ["Mundu"] = (0.10f, false),
                    ["Shoes"] = (0.35f, false),
                    ["Hair"] = (0.08f, true),
                    ["Eyes"] = (0.85f, false),
                    ["Teeth"] = (0.6f, false),
                    ["Eyebrows"] = (0.1f, true),
                    ["Eyelashes"] = (0.1f, true),
                };
                foreach (SkinnedMeshRenderer part in _person.GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    DressPart(look, part);
                }
            }

            void DressPart(Dictionary<string, (float smoothness, bool cutout)> look, SkinnedMeshRenderer part)
            {
                string key = look.Keys.FirstOrDefault(k => part.name.StartsWith(k, StringComparison.Ordinal));
                if (key == null)
                {
                    Debug.LogWarning("IDUKKI_WARN character part with no material rule: " + part.name);
                    return;
                }
                part.updateWhenOffscreen = false;
                part.skinnedMotionVectors = false;
                string picture = key == "Clothes" && Tex("Shirt", "Albedo") ? "Shirt" : key;
                Texture2D albedo = Tex(picture, "Albedo");
                if (!albedo)
                {
                    throw new FileNotFoundException("Missing texture for " + picture);
                }
                // The mundu as his hands leave it has two sides in one place, each lit for itself: seen from its own side only, or both are drawn over each
                // other.
                bool twoSided = part.name is "Mundu" or "MunduOverShirt" or "MunduAstride";
                if (key is "Body" or "Head")
                {
                    part.sharedMaterial = MaterialLibrary.Skin(
                        $"M_{_who}_" + picture,
                        albedo,
                        Tex(picture, "Normal"),
                        look[key].smoothness
                    );
                    return;
                }

                part.sharedMaterial = MaterialLibrary.Character(
                    $"M_{_who}_" + picture + (twoSided ? "Tied" : ""),
                    albedo,
                    key is "Eyebrows" or "Boxer" ? null : Tex(picture, "Normal"),
                    look[key].smoothness,
                    look[key].cutout,
                    highlights: key is not ("Hair" or "Eyebrows" or "Eyelashes")
                );
                if (picture == "Shirt")
                {
                    part.sharedMaterial.SetColor("_BaseColor", ShirtAsHeComes); // the shirt's picture is white cotton; its colour is the material's
                }

                if (key is "Clothes" or "Mundu" or "Boxer")
                {
                    MakeItCloth(part.sharedMaterial, key, twoSided);
                }
            }

            void MakeItCloth(Material cloth, string key, bool twoSided)
            {
                // Cloth is one layer, seen from both sides at every hem and sleeve. The mundu's picture covers the whole cloth,
                // so its weave is laid over it as a detail that repeats: faintly, a weave to be felt, not squared paper seen from across the road.
                cloth.SetFloat("_Cull", (float)(twoSided ? UnityEngine.Rendering.CullMode.Back : UnityEngine.Rendering.CullMode.Off));
                cloth.doubleSidedGI = true;
                WornCloth.Matt(cloth);
                if (key == "Mundu" && Tex("Clothes", "Normal"))
                {
                    cloth.SetTexture("_DetailNormalMap", Tex("Clothes", "Normal"));
                    cloth.SetTextureScale("_DetailAlbedoMap", new Vector2(5.2f, 2.3f));
                    cloth.SetFloat("_DetailNormalMapScale", 0.28f);
                    cloth.EnableKeyword("_DETAIL_MULX2");
                }
                // The boxer's knit repeats every 16 mm; its picture goes once round him and from hem to waist.
                if (key == "Boxer" && Tex("Boxer", "Normal"))
                {
                    cloth.SetTexture("_DetailNormalMap", Tex("Boxer", "Normal"));
                    cloth.SetTextureScale("_DetailAlbedoMap", new Vector2(62f, 15f));
                    cloth.SetFloat("_DetailNormalMapScale", 0.5f);
                    cloth.EnableKeyword("_DETAIL_MULX2");
                }
                EditorUtility.SetDirty(cloth);
            }

            void CheckTheBody()
            {
                // A person is a person's size. A model that arrives scaled or stretched is refused here, not discovered in the game.
                // Measured on his points as they stand, not on the importer's boxes: those lie in the frame of whichever bone tops each part, and
                // a tilted box round a head reads a decimetre taller than the man.
                float low = float.MaxValue;
                float high = float.MinValue;
                var standing = new Mesh();
                foreach (SkinnedMeshRenderer part in _person.GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    part.BakeMesh(standing, true);
                    foreach (Vector3 v in standing.vertices)
                    {
                        float y = part.transform.TransformPoint(v).y;
                        low = Mathf.Min(low, y);
                        high = Mathf.Max(high, y);
                    }
                }
                Object.DestroyImmediate(standing);
                if (high - low < 1.5f || high - low > 1.9f)
                {
                    throw new System.InvalidOperationException(
                        $"The character is {high - low:0.00} m tall: the model was exported at the wrong scale."
                    );
                }

                foreach (Transform bone in _person.GetComponentsInChildren<Transform>())
                {
                    if ((bone.localScale - Vector3.one).sqrMagnitude > 1e-4f)
                    {
                        throw new System.InvalidOperationException(
                            $"'{bone.name}' in the character has scale {bone.localScale}: apply all transforms before exporting, or Humanoid "
                                + $"animation will stretch it."
                        );
                    }
                }
                // Culling box. The importer's box is the rest pose in the mesh's own frame, which is wrong the moment the figure sits, bends
                // or is seen from inside (the driver's arms vanished from the driver's own view). No part of a person is ever more than
                // an arm's reach from the hips, so every part gets one generous box that travels with the hips.
                _hips = _person
                    .GetComponentsInChildren<Transform>()
                    // the bone, by its whole name: a part of the body may be called anything
                    .FirstOrDefault(b => b.name.EndsWith(":Hips", StringComparison.Ordinal));
                if (!_hips)
                {
                    throw new System.InvalidOperationException("The character has no hips bone to hang its culling box on.");
                }

                foreach (SkinnedMeshRenderer part in _person.GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    part.rootBone = _hips;
                    part.localBounds = new Bounds(Vector3.zero, Vector3.one * (2f * Reach));
                }
            }

            void LetHimFoldByHand()
            {
                // The folding by hand is one of our own movements and kept locked (decision 0010): without the key he folds it at once.
                var moves = AssetDatabase.LoadAssetAtPath<TextAsset>(Cast.FoldingByHand(_who));
                if (moves)
                {
                    _person.AddComponent<Idukki.People.MunduMovement>().Configure(moves, Worn("Mundu"), Worn("Body"));
                }
            }

            /// <summary>Under each way of wearing his clothes the faces that cloth covers are not drawn (P-0070).</summary>
            void LeaveOutWhatIsCovered(Idukki.People.Mundu dressed, Idukki.People.Mundu.Clothes clothes)
            {
                string covered = $"{_gen}/Characters/{_who}"; // a folder for each: the player and the village's man may be two
                if (!AssetDatabase.IsValidFolder(covered))
                {
                    AssetDatabase.CreateFolder(_gen + "/Characters", _who);
                }

                Mesh under = CoveredSkin.UnderTheShirt(_person, clothes.MunduDown, clothes.Shirt, covered);
                dressed.LeaveOut(
                    CoveredSkin.Bodies(_person, Worn("Body"), clothes.Shirt, clothes.MunduDownBare, clothes.MunduUp, covered),
                    Worn("Boxer")
                );
                clothes.MunduDown.sharedMesh = under;
                float ribs = _person.transform.InverseTransformPoint(_hips.position).y + 0.20f;
                clothes.Shirt.sharedMesh = CoveredSkin.OneLayer(_person, clothes.Shirt, ribs, covered);
            }

            GameObject PutClothesOn()
            {
                if (Worn("Mundu") && Worn("MunduDown"))
                {
                    var clothes = new Idukki.People.Mundu.Clothes
                    {
                        MunduUp = Worn("Mundu"),
                        MunduUpOverShirt = Worn("MunduOverShirt"),
                        MunduUpSitting = Worn("MunduSits"),
                        MunduAstride = Worn("MunduAstride"),
                        MunduDown = Worn("MunduDown"),
                        MunduDownBare = Worn("MunduBare"),
                        Shirt = Worn("Clothes"),
                        ShirtSitting = Worn("ClothesSits"),
                        ShirtTucked = Worn("ClothesTucked"),
                    };
                    var dressed = _person.AddComponent<Idukki.People.Mundu>();
                    dressed.Configure(clothes, new[] { Worn("Body"), Worn("Head"), Worn("Boxer") }.Where(r => r).ToArray()); // let down unless he folds it up
                    LeaveOutWhatIsCovered(dressed, clothes);

                    // There is one of him and he is always near: no simpler shapes, for layers that lie on one another are not made simpler alike
                    // and come through (P-0071).
                    foreach (SkinnedMeshRenderer part in _person.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                    {
                        part.forceMeshLod = 0;
                    }
                    LetHimFoldByHand();
                }
                var animator = _person.GetComponent<Animator>();
                if (!animator)
                {
                    animator = _person.AddComponent<Animator>();
                }

                Cast.About about = Cast.Of(_who);
                _person.AddComponent<OpenWorld.People.BodyBuild>().Configure(about.build, about.eyes);
                animator.avatar = _avatar;
                animator.runtimeAnimatorController = _controller;
                animator.applyRootMotion = false;
                // The player's own hands and feet are worked out unseen too: looked at again, his hand was open beside the grip for one picture (P-0125).
                animator.cullingMode = _who == Cast.Player ? AnimatorCullingMode.AlwaysAnimate : AnimatorCullingMode.CullUpdateTransforms;
                _person.AddComponent<OpenWorld.People.FootPlacement>();
                var prefab = PrefabUtility.SaveAsPrefabAsset(_person, Cast.Prefab(_gen, _who));
                Object.DestroyImmediate(_person);
                Debug.Log(
                    $"IDUKKI_HUMAN avatar ok, walk {Gait.Walk:0.00} m/s, jog {_jog.averageSpeed.magnitude:0.00} m/s, run {Gait.Run:0.00} m/s, "
                        + $"clips {_idle.length:0.0}/{_walk.length:0.00}/{_run.length:0.00}/{_drive.length:0.0} s"
                );
                return prefab;
            }

            Texture2D Tex(string part, string kind) => AssetDatabase.LoadAssetAtPath<Texture2D>(Cast.Picture(_who, part, kind));

            SkinnedMeshRenderer Worn(string part) =>
                _person.GetComponentsInChildren<SkinnedMeshRenderer>(true).FirstOrDefault(r => r.name == part);
        }
    }
}
