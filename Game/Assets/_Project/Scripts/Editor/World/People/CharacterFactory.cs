using System.IO;
using System.Linq;
using Idukki.Editor.Art;
using UnityEditor;
using UnityEngine;
using StringComparison = System.StringComparison;

namespace Idukki.Editor.World
{
    /// <summary>
    /// Builds the people prefabs from the models in Art/Characters (who is who: Cast) and the motion-capture clips
    /// made by make_human_anims.py (CMU, free for any use): materials, a Humanoid animator with standing, walking, jogging, running and driving,
    /// and the prefab. Sources and licences: docs/CHARACTERS.md and docs/ATTRIBUTION.md.
    /// </summary>
    public static partial class CharacterFactory
    {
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
        static readonly string[] Harms = System.Enum.GetNames(typeof(OpenWorld.Rules.People.Taken));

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

        /// <summary>One of those who can be the player, with everything he can wear and do.</summary>
        public static GameObject CreateHuman(string gen, string who, out Gait gait)
        {
            var work = new HumanWork(gen, who);
            GameObject made = work.Run();
            gait = work.Gait;
            return made;
        }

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
                DressPart(list, skin, name, dye, look, dir, hips);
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
            person.AddComponent<OpenWorld.People.FootPlacement>();
            return person;
        }

        static void DressPart(PartList list, SkinnedMeshRenderer skin, string name, Color dye, string look, string dir, Transform hips)
        {
            Part part = list.parts.First(p => skin.name.StartsWith(p.part, StringComparison.Ordinal));
            bool cloth = part.part == "Clothes";
            bool hair = part.part is "Hair" or "Eyebrows" or "Eyelashes";
            if (part.textures.Length != skin.sharedMesh.subMeshCount)
            {
                throw new System.InvalidOperationException(
                    $"{name} {part.part}: {part.textures.Length} pictures for {skin.sharedMesh.subMeshCount} parts."
                );
            }

            int piece = -1;
            skin.sharedMaterials = System.Array.ConvertAll(part.textures, t =>
            {
                piece++;
                string shade = cloth && dye != Color.white ? "_" + look : "";
                if (part.part is "Body" or "Head")
                {
                    return MaterialLibrary.Skin("M_" + t.Substring(2, t.Length - 6), MaterialLibrary.Load<Texture2D>(dir + t), null, 0.26f);
                }

                Material m = MaterialLibrary.Character(
                    "M_" + t.Substring(2, t.Length - 6) + shade,
                    MaterialLibrary.Load<Texture2D>(dir + t),
                    null,
                    part.part switch
                    {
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
                    WornCloth.Matt(m);
                    m.SetColor("_BaseColor", dye);
                    WornCloth.Creased(
                        m,
                        WornCloth.PicturesAMetre(skin.sharedMesh, piece),
                        name.EndsWith("Police", StringComparison.Ordinal) ? 0.2f : 0.45f
                    );
                }
                return m; // cloth is one layer, seen from both sides at every hem
            });
            skin.updateWhenOffscreen = false;
            skin.skinnedMotionVectors = false;
            skin.rootBone = hips;
            skin.localBounds = new Bounds(Vector3.zero, Vector3.one * (2f * Reach));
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
