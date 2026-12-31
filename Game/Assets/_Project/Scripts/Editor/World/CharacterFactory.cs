using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Idukki.Editor.Art;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using StringComparison = System.StringComparison;

namespace Idukki.Editor.World
{
    /// <summary>
    /// Builds the people prefabs from the models made by Tools/blender/make_human.py (MakeHuman base, CC0) and the motion-capture clips
    /// made by make_human_anims.py (CMU, free for any use): materials, a Humanoid animator with standing, walking, jogging, running and driving,
    /// and the prefab. Sources and licences: docs/CHARACTERS.md and docs/ATTRIBUTION.md.
    /// </summary>
    public static class CharacterFactory
    {
        const string Dir = "Assets/_Project/Art/Characters/Human_A/";
        const string Licensed = "Assets/_Project/Art/Characters/Licensed/Animations/";

        /// <summary>Clip speeds in metres per second, as captured: the game matches its walking and running to these so feet do not slide.</summary>
        public struct Gait
        {
            public float Walk;
            public float Run;
        }

        /// <summary>Farthest any part of a person gets from their hips, in metres: an arm stretched overhead, with room to spare.</summary>
        public const float Reach = 1.3f;

        /// <summary>The light blue of the shirt he starts in. The shop's other shirts are the same cloth in other colours.</summary>
        public static readonly Color ShirtAsHeComes = new Color(0.72f, 0.82f, 0.93f);

        /// <summary>The clips that are things people do, besides getting about.</summary>
        public static readonly string[] Actions =
        {
            "Jump",
            "Leap",
            "JumpLand",
            "Fall",
            "Land",
            "Roll",
            "Climb",
            "Swim",
            "SwimUnder",
            "SwimOut",
            "Dive",
            "Tread",
            "Push",
            "FlipStart",
            "FlipLoop",
            "FlipLand",
            "Slide",
            "SlashA",
            "SlashB",
            "SlashC",
            "Guard",
            "Death",
            "Struck",
            "Punch",
            "Jab",
            "Reel",
            "Drink",
            "Sit",
            "SitTalk",
            "FoldArms",
            "Chat",
            "Phone",
            "Pick",
            "Hand",
            "Chop",
            "Rise",
            "Sweep",
        };

        /// <summary>How somebody takes a blow, falls, dies and gets up (Rules/People/ShownHarm).</summary>
        static readonly string[] Harms = System.Enum.GetNames(typeof(Idukki.Rules.People.Taken));

        static string StandIn(string movement) =>
            movement switch
            {
                "SwimUnder" => "Swim",
                "SwimOut" => "Tread",
                "Dive" => "Fall",
                "Jump" or "Leap" => "JumpStart",
                "JumpLand" => "Land",
                "LimpWalk" or "ArmWalk" => "Walk",
                "LimpRun" or "ArmRun" => "Run",
                "LimpIdle" or "ArmIdle" => "Idle",
                _ when Harms.Contains(movement) => movement.StartsWith("Hit", StringComparison.Ordinal) ? "Struck"
                : movement.StartsWith("Rise", StringComparison.Ordinal) ? "Rise"
                : "Death",
                _ => movement,
            };

        public static GameObject CreateHuman(string gen, out Gait gait)
        {
            if (!AssetDatabase.IsValidFolder(gen + "/Characters"))
            {
                AssetDatabase.CreateFolder(gen, "Characters");
            }

            var model = MaterialLibrary.Load<GameObject>(Dir + "SM_Character_Human_A.fbx");
            Avatar avatar = AssetDatabase.LoadAllAssetsAtPath(Dir + "SM_Character_Human_A.fbx").OfType<Avatar>().FirstOrDefault();
            if (!avatar || !avatar.isValid || !avatar.isHuman)
            {
                throw new System.InvalidOperationException(
                    "The character has no valid Humanoid avatar: check the import log for SM_Character_Human_A.fbx."
                );
            }

            AnimationClip Clip(string name)
            {
                // A movement under a licence that lets it be in the game but not handed out (Mixamo) lies in a folder that is never committed
                // (Art/Characters/Licensed, see docs/CHARACTERS.md) and is taken in place of our own of the same name where it is there.
                // Where we have no clip of our own for a movement, another of ours stands in (under water he swims as at the surface).
                string licensed = Licensed + "ANIM_Human_" + name + ".fbx",
                    own = Dir + "Animations/ANIM_Human_" + name + ".fbx",
                    file = File.Exists(licensed) ? licensed
                    : File.Exists(own) ? own
                    : Dir + "Animations/ANIM_Human_" + StandIn(name) + ".fbx";
                if (file == licensed)
                {
                    // always by the import rules as they are now (its lift, AssetImportRules)
                    AssetDatabase.ImportAsset(licensed, ImportAssetOptions.ForceUpdate);
                }

                AnimationClip clip = AssetDatabase
                    .LoadAllAssetsAtPath(file)
                    .OfType<AnimationClip>()
                    .FirstOrDefault(c => !c.name.StartsWith("__preview__", StringComparison.Ordinal));
                if (file == licensed)
                {
                    Debug.Log(
                        "IDUKKI_HUMAN the movement "
                            + name
                            + " is the licensed one ("
                            + (clip ? clip.length.ToString("0.00", CultureInfo.InvariantCulture) + " s" : "NOT READ")
                            + ")"
                    );
                }

                if (!clip)
                {
                    throw new FileNotFoundException("Missing animation clip: " + name);
                }

                if (!clip.isHumanMotion)
                {
                    throw new System.InvalidOperationException(name + " did not import as a Humanoid clip.");
                }

                return clip;
            }
            AnimationClip idle = Clip("Idle");
            AnimationClip walk = Clip("Walk");
            AnimationClip jog = Clip("Jog");
            AnimationClip run = Clip("Run");
            AnimationClip drive = Clip("Drive");
            gait = new Gait
            {
                Walk = walk.averageSpeed.magnitude > 0.3f ? walk.averageSpeed.magnitude : 1.35f,
                Run = run.averageSpeed.magnitude > 1.5f ? run.averageSpeed.magnitude : 3.4f,
            };

            // Animator: one blend from standing through walking to running by speed, and a seated driving state.
            // Made again in place: the file keeps its identity, so every person and scene that points at it still does, and a changed clip
            // needs only this method run again (CharacterPreview.Remake), not an import of the world. Deleting it and making a new one gave
            // it a new identity each time and left the scenes pointing at nothing.
            string controllerPath = gen + "/Characters/AC_Human.controller";
            AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
            if (controller)
            {
                foreach (Object part in AssetDatabase.LoadAllAssetsAtPath(controllerPath))
                {
                    if (part && part != controller)
                    {
                        Object.DestroyImmediate(part, true);
                    }
                }

                controller.layers = System.Array.Empty<AnimatorControllerLayer>();
                controller.parameters = System.Array.Empty<AnimatorControllerParameter>();
                controller.AddLayer("Base Layer");
            }
            else
            {
                controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
            }

            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            controller.AddParameter("Driving", AnimatorControllerParameterType.Bool);
            AnimatorState moving = controller.CreateBlendTreeInController("Locomotion", out BlendTree tree, 0);
            tree.blendParameter = "Speed";
            tree.useAutomaticThresholds = false;
            tree.AddChild(idle, 0f);
            tree.AddChild(walk, gait.Walk);
            tree.AddChild(jog, Mathf.Clamp(jog.averageSpeed.magnitude, gait.Walk + 0.4f, gait.Run - 0.3f));
            tree.AddChild(run, gait.Run);
            AnimatorStateMachine machine = controller.layers[0].stateMachine;
            AnimatorState seated = machine.AddState("Drive");
            seated.motion = drive;
            machine.defaultState = moving;
            AnimatorStateTransition sit = moving.AddTransition(seated);
            sit.AddCondition(AnimatorConditionMode.If, 0f, "Driving");
            sit.hasExitTime = false;
            sit.duration = 0.15f;
            AnimatorStateTransition stand = seated.AddTransition(moving);
            stand.AddCondition(AnimatorConditionMode.IfNot, 0f, "Driving");
            stand.hasExitTime = false;
            stand.duration = 0.15f;
            // Actions: started by name from PlayerBody, played at "ActSpeed". Any person with this controller can do them all.
            controller.AddParameter("ActSpeed", AnimatorControllerParameterType.Float);
            AnimatorControllerParameter[] parameters = controller.parameters;
            foreach (AnimatorControllerParameter p in parameters)
            {
                if (p.name == "ActSpeed")
                {
                    p.defaultFloat = 1f;
                }
            }

            controller.parameters = parameters;
            About(Idukki.Rules.People.Goes.Limps, Clip("LimpIdle"), Clip("LimpWalk"), Clip("LimpRun"));
            About(Idukki.Rules.People.Goes.HoldsHisArm, Clip("ArmIdle"), Clip("ArmWalk"), Clip("ArmRun"));
            foreach (string action in Actions.Concat(Harms))
            {
                AnimatorState act = machine.AddState(action);
                act.motion = Clip(action);
                act.speedParameterActive = true;
                act.speedParameter = "ActSpeed";
            }
            // Standing, walking and running of somebody with a bad leg or arm, by the same speed.
            void About(Idukki.Rules.People.Goes how, AnimationClip stands, AnimationClip walks, AnimationClip runs)
            {
                AnimatorState state = controller.CreateBlendTreeInController(how.ToString(), out BlendTree by, 0);
                by.blendParameter = "Speed";
                by.useAutomaticThresholds = false;
                float w = Mathf.Max(0.5f, walks.averageSpeed.magnitude);
                float r = Mathf.Max(w + 0.4f, runs.averageSpeed.magnitude);
                by.AddChild(stands, 0f);
                by.AddChild(walks, w);
                by.AddChild(runs, r);
                Debug.Log($"IDUKKI_HUMAN {state.name}: walks at {w:0.00}, runs at {r:0.00} m/s");
            }

            AnimatorControllerLayer[] layers = controller.layers;
            layers[0].iKPass = true;
            controller.layers = layers; // hands go to the steering wheel by IK
            EditorUtility.SetDirty(controller);

            var person = (GameObject)Object.Instantiate(model);
            person.name = "PF_Character_Human_A";
            Texture2D Tex(string part, string kind) =>
                AssetDatabase.LoadAssetAtPath<Texture2D>(Dir + "T_Human_A_" + part + "_" + kind + ".png");
            var look = new Dictionary<string, (float smoothness, bool cutout)>
            {
                ["Body"] = (0.22f, false),
                ["Head"] = (0.22f, false),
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
            foreach (SkinnedMeshRenderer part in person.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                string key = look.Keys.FirstOrDefault(k => part.name.StartsWith(k, StringComparison.Ordinal));
                if (key == null)
                {
                    Debug.LogWarning("IDUKKI_WARN character part with no material rule: " + part.name);
                    continue;
                }
                string picture = key == "Clothes" && Tex("Shirt", "Albedo") ? "Shirt" : key;
                Texture2D albedo = Tex(picture, "Albedo");
                if (!albedo)
                {
                    throw new FileNotFoundException("Missing texture for " + picture);
                }
                // The mundu as his hands leave it has two sides in one place, each lit for itself: seen from its own side only, or both are drawn over each
                // other.
                bool twoSided = part.name is "Mundu" or "MunduOverShirt";
                part.sharedMaterial = MaterialLibrary.Character(
                    "M_Human_A_" + picture + (twoSided ? "Tied" : ""),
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
                    // Cloth is one layer, seen from both sides at every hem and sleeve. The mundu's picture covers the whole cloth,
                    // so its weave is laid over it as a detail that repeats: faintly, a weave to be felt, not squared paper seen from across the road.
                    Material cloth = part.sharedMaterial;
                    cloth.SetFloat("_Cull", (float)(twoSided ? UnityEngine.Rendering.CullMode.Back : UnityEngine.Rendering.CullMode.Off));
                    cloth.doubleSidedGI = true;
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
                part.updateWhenOffscreen = false;
                part.skinnedMotionVectors = false;
            }
            // A person is a person's size. A model that arrives scaled or stretched is refused here, not discovered in the game.
            // Measured on his points as they stand, not on the importer's boxes: those lie in the frame of whichever bone tops each part, and
            // a tilted box round a head reads a decimetre taller than the man.
            float low = float.MaxValue,
                high = float.MinValue;
            var standing = new Mesh();
            foreach (SkinnedMeshRenderer part in person.GetComponentsInChildren<SkinnedMeshRenderer>())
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

            foreach (Transform bone in person.GetComponentsInChildren<Transform>())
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
            Transform hips = person
                .GetComponentsInChildren<Transform>()
                // the bone, by its whole name: a part of the body may be called anything
                .FirstOrDefault(b => b.name.EndsWith(":Hips", StringComparison.Ordinal));
            if (!hips)
            {
                throw new System.InvalidOperationException("The character has no hips bone to hang its culling box on.");
            }

            foreach (SkinnedMeshRenderer part in person.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                part.rootBone = hips;
                part.localBounds = new Bounds(Vector3.zero, Vector3.one * (2f * Reach));
            }
            SkinnedMeshRenderer Worn(string part) =>
                person.GetComponentsInChildren<SkinnedMeshRenderer>(true).FirstOrDefault(r => r.name == part);
            if (Worn("Mundu") && Worn("MunduDown"))
            {
                var clothes = new Idukki.People.Mundu.Clothes
                {
                    MunduUp = Worn("Mundu"),
                    MunduUpOverShirt = Worn("MunduOverShirt"),
                    MunduUpSitting = Worn("MunduSits"),
                    MunduDown = Worn("MunduDown"),
                    MunduDownBare = Worn("MunduBare"),
                    Shirt = Worn("Clothes"),
                    ShirtSitting = Worn("ClothesSits"),
                    ShirtTucked = Worn("ClothesTucked"),
                };
                var dressed = person.AddComponent<Idukki.People.Mundu>();
                dressed.Configure(clothes, new[] { Worn("Body"), Worn("Head"), Worn("Boxer") }); // let down unless he folds it up
                string covered = gen + "/Characters";
                Mesh under = CoveredSkin.UnderTheShirt(person, clothes.MunduDown, clothes.Shirt, covered);
                dressed.LeaveOut(
                    CoveredSkin.Bodies(person, Worn("Body"), clothes.Shirt, clothes.MunduDownBare, clothes.MunduUp, covered),
                    Worn("Boxer")
                );
                clothes.MunduDown.sharedMesh = under;
                float ribs = person.transform.InverseTransformPoint(hips.position).y + 0.20f;
                clothes.Shirt.sharedMesh = CoveredSkin.OneLayer(person, clothes.Shirt, ribs, covered);

                // There is one of him and he is always near: no simpler shapes, for layers that lie on one another are not made simpler alike and come through
                // (P-0071).
                foreach (SkinnedMeshRenderer part in person.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    part.forceMeshLod = 0;
                }
                // The folding by hand is one of our own movements and kept locked (decision 0010): without the key he folds it at once.
                var moves = AssetDatabase.LoadAssetAtPath<TextAsset>(MunduMoves);
                if (moves)
                {
                    person.AddComponent<Idukki.People.MunduMovement>().Configure(moves, Worn("Mundu"), Worn("Body"));
                }
            }
            var animator = person.GetComponent<Animator>();
            if (!animator)
            {
                animator = person.AddComponent<Animator>();
            }

            animator.avatar = avatar;
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            person.AddComponent<Idukki.People.FootPlacement>();
            var prefab = PrefabUtility.SaveAsPrefabAsset(person, gen + "/Characters/PF_Character_Human_A.prefab");
            Object.DestroyImmediate(person);
            Debug.Log(
                $"IDUKKI_HUMAN avatar ok, walk {gait.Walk:0.00} m/s, jog {jog.averageSpeed.magnitude:0.00} m/s, run {gait.Run:0.00} m/s, "
                    + $"clips {idle.length:0.0}/{walk.length:0.00}/{run.length:0.00}/{drive.length:0.0} s"
            );
            return prefab;
        }

        const string MunduMoves = "Assets/_Project/Art/Characters/Licensed/Animations/MunduMoves.bytes";
        const string PeopleDir = "Assets/_Project/Art/Characters/People/";

        [System.Serializable]
        sealed class PartList
        {
            public Part[] parts;
        }

        [System.Serializable]
        sealed class Part
        {
            public string part;
            public string[] textures;
        }

        /// <summary>One of the people of Tools/blender/make_people.py: the same movements as the player's character on a body of his or her own.</summary>
        public static GameObject CreatePerson(string gen, string name, string look, Color dye)
        {
            string dir = PeopleDir + name + "/";
            string file = dir + "SM_Character_" + name + ".fbx";
            var person = (GameObject)Object.Instantiate(MaterialLibrary.Load<GameObject>(file));
            person.name = "PF_Person_" + look;
            Avatar avatar = AssetDatabase.LoadAllAssetsAtPath(file).OfType<Avatar>().FirstOrDefault();
            if (!avatar || !avatar.isValid || !avatar.isHuman)
            {
                throw new System.InvalidOperationException(name + " has no valid Humanoid avatar.");
            }

            var list = JsonUtility.FromJson<PartList>(File.ReadAllText(dir + "materials.json"));
            Transform hips = person.GetComponentsInChildren<Transform>().First(b => b.name.EndsWith(":Hips", StringComparison.Ordinal));
            foreach (SkinnedMeshRenderer skin in person.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                Part part = list.parts.First(p => skin.name.StartsWith(p.part, StringComparison.Ordinal));
                bool cloth = part.part == "Clothes";
                bool hair = part.part is "Hair" or "Eyebrows";
                if (part.textures.Length != skin.sharedMesh.subMeshCount)
                {
                    throw new System.InvalidOperationException(
                        $"{name} {part.part}: {part.textures.Length} pictures for {skin.sharedMesh.subMeshCount} parts."
                    );
                }

                skin.sharedMaterials = System.Array.ConvertAll(part.textures, t =>
                {
                    string shade = cloth && dye != Color.white ? "_" + look : "";
                    Material m = MaterialLibrary.Character(
                        "M_" + t.Substring(2, t.Length - 6) + shade,
                        MaterialLibrary.Load<Texture2D>(dir + t),
                        null,
                        part.part switch
                        {
                            "Body" => 0.22f,
                            "Eyes" => 0.85f,
                            "Shoes" => 0.3f,
                            _ => 0.08f,
                        },
                        hair,
                        highlights: !hair
                    );
                    if (cloth)
                    {
                        m.SetFloat("_Cull", (float)UnityEngine.Rendering.CullMode.Off);
                        m.doubleSidedGI = true;
                        m.SetColor("_BaseColor", dye);
                        EditorUtility.SetDirty(m);
                    }
                    return m; // cloth is one layer, seen from both sides at every hem
                });
                skin.updateWhenOffscreen = false;
                skin.skinnedMotionVectors = false;
                skin.rootBone = hips;
                skin.localBounds = new Bounds(Vector3.zero, Vector3.one * (2f * Reach));
            }
            var animator = person.GetComponent<Animator>();
            if (!animator)
            {
                animator = person.AddComponent<Animator>();
            }

            animator.avatar = avatar;
            animator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(
                gen + "/Characters/AC_Human.controller"
            );
            animator.applyRootMotion = false;
            person.AddComponent<Idukki.People.FootPlacement>();
            return person;
        }

        /// <summary>Freezes a person in an animator state (edit mode has no running animator): used so previews show the driver seated.</summary>
        public static void Pose(GameObject person, string state)
        {
            var animator = person.GetComponent<Animator>();
            if (!animator || !animator.runtimeAnimatorController)
            {
                return;
            }

            animator.Rebind();
            animator.Play(state, 0, 0.3f);
            animator.Update(0f);
            animator.Update(0.05f); // the animator evaluates in edit mode when stepped by hand
        }
    }
}
