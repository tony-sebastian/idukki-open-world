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
    public static partial class CharacterFactory
    {
        sealed partial class HumanWork
        {
            const float AlmostStands = 0.1f;

            void MakeAnimator()
            {
                if (!AssetDatabase.IsValidFolder(_gen + "/Characters"))
                {
                    AssetDatabase.CreateFolder(_gen, "Characters");
                }

                _model = MaterialLibrary.Load<GameObject>(Cast.Model(_who));
                _avatar = AssetDatabase.LoadAllAssetsAtPath(Cast.Model(_who)).OfType<Avatar>().FirstOrDefault();
                if (!_avatar || !_avatar.isValid || !_avatar.isHuman)
                {
                    throw new System.InvalidOperationException(
                        _who + " has no valid Humanoid avatar: check the import log for " + Cast.Model(_who)
                    );
                }
                LoadMoves();

                // Animator: one blend from standing through walking to running by speed, and a seated driving state.
                // Made again in place: the file keeps its identity, so every person and scene that points at it still does, and a changed clip
                // needs only this method run again (CharacterPreview.Remake), not an import of the world. Deleting it and making a new one gave
                // it a new identity each time and left the scenes pointing at nothing.
                string controllerPath = _gen + "/Characters/AC_Human.controller";
                StartAnimator(controllerPath);

                _controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
                _controller.AddParameter("Driving", AnimatorControllerParameterType.Bool);
                AnimatorState moving = _controller.CreateBlendTreeInController("Locomotion", out BlendTree tree, 0);
                tree.blendParameter = "Speed";
                tree.useAutomaticThresholds = false;
                tree.AddChild(_idle, 0f);
                tree.AddChild(StandsStill(_idle, _walk), AlmostStands);
                tree.AddChild(_walk, Gait.Walk);
                tree.AddChild(_jog, Mathf.Clamp(_jog.averageSpeed.magnitude, Gait.Walk + 0.4f, Gait.Run - 0.3f));
                tree.AddChild(_run, Gait.Run);
                AnimatorStateMachine machine = _controller.layers[0].stateMachine;
                AnimatorState seated = machine.AddState("Drive");
                seated.motion = _drive;
                machine.defaultState = moving;
                SitAndStand(moving, seated);
                // Actions: started by name from PlayerBody, played at "ActSpeed". Any person with this controller can do them all.
                AddActions(machine);

                AnimatorControllerLayer[] layers = _controller.layers;
                layers[0].iKPass = true;
                _controller.layers = layers; // hands go to the steering wheel by IK
                EditorUtility.SetDirty(_controller);
            }

            void AddActions(AnimatorStateMachine machine)
            {
                _controller.AddParameter("ActSpeed", AnimatorControllerParameterType.Float);
                AnimatorControllerParameter[] parameters = _controller.parameters;
                foreach (AnimatorControllerParameter p in parameters)
                {
                    if (p.name == "ActSpeed")
                    {
                        p.defaultFloat = 1f;
                    }
                }

                _controller.parameters = parameters;
                About(OpenWorld.Rules.People.Goes.Limps, Clip("LimpIdle"), Clip("LimpWalk"), Clip("LimpRun"));
                About(OpenWorld.Rules.People.Goes.HoldsHisArm, Clip("ArmIdle"), Clip("ArmWalk"), Clip("ArmRun"));
                foreach (string action in Actions.Concat(Harms))
                {
                    AnimatorState act = machine.AddState(action);
                    act.motion = Clip(action);
                    act.speedParameterActive = true;
                    act.speedParameter = "ActSpeed";
                }
            }

            static void SitAndStand(AnimatorState moving, AnimatorState seated)
            {
                AnimatorStateTransition sit = moving.AddTransition(seated);
                sit.AddCondition(AnimatorConditionMode.If, 0f, "Driving");
                sit.hasExitTime = false;
                sit.duration = 0.15f;
                AnimatorStateTransition stand = seated.AddTransition(moving);
                stand.AddCondition(AnimatorConditionMode.IfNot, 0f, "Driving");
                stand.hasExitTime = false;
                stand.duration = 0.15f;
            }

            void LoadMoves()
            {
                _idle = Clip("Idle");
                _walk = Clip("Walk");
                _jog = Clip("Jog");
                _run = Clip("Run");
                _drive = Clip("Drive");
                Gait = new Gait
                {
                    Walk = _walk.averageSpeed.magnitude > 0.3f ? _walk.averageSpeed.magnitude : 1.35f,
                    Run = _run.averageSpeed.magnitude > 1.5f ? _run.averageSpeed.magnitude : 3.4f,
                };
            }

            void StartAnimator(string controllerPath)
            {
                _controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
                if (_controller)
                {
                    foreach (Object part in AssetDatabase.LoadAllAssetsAtPath(controllerPath))
                    {
                        if (part && part != _controller)
                        {
                            Object.DestroyImmediate(part, true);
                        }
                    }

                    _controller.layers = System.Array.Empty<AnimatorControllerLayer>();
                    _controller.parameters = System.Array.Empty<AnimatorControllerParameter>();
                    _controller.AddLayer("Base Layer");
                }
                else
                {
                    _controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
                }
            }

            static AnimationClip Clip(string name)
            {
                // A movement under a licence that lets it be in the game but not handed out (Mixamo) lies in a folder that is never committed
                // (Art/Characters/Licensed, see docs/CHARACTERS.md) and is taken in place of our own of the same name where it is there.
                // Where we have no clip of our own for a movement, another of ours stands in (under water he swims as at the surface).
                string licensed = Cast.LicensedMovements + "ANIM_Human_" + name + ".fbx";
                string own = Cast.Movements + "ANIM_Human_" + name + ".fbx";
                string file =
                    File.Exists(licensed) ? licensed
                    : File.Exists(own) ? own
                    : Cast.Movements + "ANIM_Human_" + StandIn(name) + ".fbx";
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

            // Unity plays what it mixes in step: a walk of one second mixed with a standing of eleven is played a tenth as fast, and his feet slid over the
            // road at every speed below the captured one (P-0101). So between standing and walking lies how he stands, held still for as long as a walk.
            AnimationClip StandsStill(AnimationClip stands, AnimationClip walks)
            {
                string path = $"{_gen}/Characters/ANIM_Still_{stands.name.Split('|').Last()}.anim";
                var still = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
                if (!still)
                {
                    still = new AnimationClip();
                    AssetDatabase.CreateAsset(still, path);
                }

                still.ClearCurves();
                foreach (EditorCurveBinding b in AnimationUtility.GetCurveBindings(stands))
                {
                    float at = AnimationUtility.GetEditorCurve(stands, b).Evaluate(0f);
                    AnimationUtility.SetEditorCurve(still, b, AnimationCurve.Constant(0f, walks.length, at));
                }

                AnimationClipSettings how = AnimationUtility.GetAnimationClipSettings(stands);
                how.startTime = 0f;
                how.stopTime = walks.length;
                AnimationUtility.SetAnimationClipSettings(still, how);
                EditorUtility.SetDirty(still);
                return still;
            }

            // Standing, walking and running of somebody with a bad leg or arm, by the same speed.
            void About(OpenWorld.Rules.People.Goes how, AnimationClip stands, AnimationClip walks, AnimationClip runs)
            {
                AnimatorState state = _controller.CreateBlendTreeInController(how.ToString(), out BlendTree by, 0);
                by.blendParameter = "Speed";
                by.useAutomaticThresholds = false;
                float w = Mathf.Max(0.5f, walks.averageSpeed.magnitude);
                float r = Mathf.Max(w + 0.4f, runs.averageSpeed.magnitude);
                by.AddChild(stands, 0f);
                by.AddChild(StandsStill(stands, walks), AlmostStands);
                by.AddChild(walks, w);
                by.AddChild(runs, r);
                Debug.Log($"IDUKKI_HUMAN {state.name}: walks at {w:0.00}, runs at {r:0.00} m/s");
            }
        }
    }
}
