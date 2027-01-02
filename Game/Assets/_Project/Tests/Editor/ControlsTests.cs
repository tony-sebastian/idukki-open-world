using System.Linq;
using NUnit.Framework;
using OpenWorld.Controls;

namespace Idukki.Tests
{
    /// <summary>Key bindings: sensible defaults, no key doing two things, and changes that can be undone.</summary>
    public sealed class ControlsTests
    {
        GameControls _controls;

        [SetUp]
        public void Make() => _controls = new GameControls(false);

        [TearDown]
        public void Dispose()
        {
            _controls.Asset.Disable();
            UnityEngine.Object.DestroyImmediate(_controls.Asset);
        }

        GameControls.Entry Entry(string label) => _controls.Rebindable.First(e => e.Label == label);

        [Test]
        public void DrivingStartsOnWasdAndTheArrowKeys()
        {
            Assert.AreEqual("<Keyboard>/w", GameControls.Path(Entry("Accelerate"), false));
            Assert.AreEqual("<Keyboard>/upArrow", GameControls.Path(Entry("Accelerate"), true));
            Assert.AreEqual("<Keyboard>/s", GameControls.Path(Entry("Brake and reverse"), false));
            Assert.AreEqual("<Keyboard>/a", GameControls.Path(Entry("Steer left"), false));
            Assert.AreEqual("<Keyboard>/d", GameControls.Path(Entry("Steer right"), false));
            Assert.AreEqual("<Keyboard>/space", GameControls.Path(Entry("Handbrake"), false));
        }

        [Test]
        public void NoKeyDoesTwoThingsAtOnceByDefault()
        {
            foreach (ControlContext situation in new[] { ControlContext.Driving, ControlContext.OnFoot }) // the keys live together in each situation
            {
                var used = _controls
                    .Rebindable.Where(e => e.Context == situation || e.Context == ControlContext.Always)
                    .SelectMany(e => new[] { GameControls.Path(e, false), GameControls.Path(e, true) })
                    .Where(p => p.Length > 0)
                    .ToList();
                Assert.AreEqual(used.Count, used.Distinct().Count(), situation.ToString());
            }
        }

        [Test]
        public void ADrivingKeyAndAnOnFootKeyMayBeTheSame()
        {
            _controls.SetKey(Entry("Jump"), false, "<Keyboard>/h"); // H is the horn at the wheel
            Assert.AreEqual("<Keyboard>/h", GameControls.Path(Entry("Jump"), false));
            Assert.AreEqual("<Keyboard>/h", GameControls.Path(Entry("Horn"), false), "the horn keeps its key");
        }

        [Test]
        public void AKeyUsedEverywhereClashesWithBothSituations()
        {
            _controls.SetKey(Entry("Horn"), false, "<Keyboard>/f"); // F gets in and out, at the wheel too
            Assert.AreEqual("<Keyboard>/h", GameControls.Path(Entry("Get in or out of a vehicle"), false), "the two swapped");
        }

        [Test]
        public void OnlyTheControlsForTheSituationAreLive()
        {
            Assert.IsTrue(_controls.Driving.enabled);
            Assert.IsFalse(_controls.OnFoot.enabled);
            _controls.Mode = ControlContext.OnFoot;
            Assert.IsFalse(_controls.Driving.enabled);
            Assert.IsTrue(_controls.OnFoot.enabled);
            _controls.Paused = true;
            Assert.IsFalse(_controls.Driving.enabled);
            Assert.IsFalse(_controls.OnFoot.enabled);
            Assert.IsTrue(_controls.Pause.enabled, "the menu key always works");
            _controls.Paused = false;
            Assert.IsTrue(_controls.OnFoot.enabled);
        }

        [Test]
        public void AKeyCanBeChanged()
        {
            _controls.SetKey(Entry("Horn"), false, "<Keyboard>/g");
            Assert.AreEqual("<Keyboard>/g", GameControls.Path(Entry("Horn"), false));
            Assert.AreEqual("G", GameControls.KeyName(Entry("Horn"), false));
        }

        [Test]
        public void TakingAnotherActionsKeySwapsTheTwo()
        {
            _controls.SetKey(Entry("Horn"), false, "<Keyboard>/w");
            Assert.AreEqual("<Keyboard>/w", GameControls.Path(Entry("Horn"), false));
            Assert.AreEqual("<Keyboard>/h", GameControls.Path(Entry("Accelerate"), false));
        }

        [Test]
        public void AnEmptySecondKeyCanBeFilledAndSaysSoUntilThen()
        {
            Assert.AreEqual("Not set", GameControls.KeyName(Entry("Handbrake"), true));
            _controls.SetKey(Entry("Handbrake"), true, "<Keyboard>/b");
            Assert.AreEqual("B", GameControls.KeyName(Entry("Handbrake"), true));
        }

        [Test]
        public void ResetBringsBackTheShippedKeys()
        {
            _controls.SetKey(Entry("Horn"), false, "<Keyboard>/w");
            _controls.ResetToDefaults();
            Assert.AreEqual("<Keyboard>/h", GameControls.Path(Entry("Horn"), false));
            Assert.AreEqual("<Keyboard>/w", GameControls.Path(Entry("Accelerate"), false));
        }

        [Test]
        public void AGamepadButtonCanBeChangedSwapsAndIsSaved()
        {
            Assert.AreEqual("A", GameControls.PadName(Entry("Handbrake")));
            Assert.AreEqual("", GameControls.PadName(Entry("Accelerate")), "a trigger does it");
            _controls.SetPad(Entry("Horn"), "<Gamepad>/buttonSouth");
            Assert.AreEqual("A", GameControls.PadName(Entry("Horn")));
            Assert.AreEqual("<Gamepad>/leftStickPress", GameControls.PadPath(Entry("Handbrake")), "the two swapped");
            Assert.AreEqual("A", GameControls.PadName(Entry("Jump")), "on foot it still jumps");
            var other = new GameControls(false);
            other.Deserialize(_controls.Serialize());
            Assert.AreEqual("<Gamepad>/buttonSouth", GameControls.PadPath(other.Rebindable.First(e => e.Label == "Horn")));
            other.Asset.Disable();
            UnityEngine.Object.DestroyImmediate(other.Asset);
        }

        [Test]
        public void EveryLineSpokenHasItsMalayalamLetters()
        {
            foreach (OpenWorld.People.Person.Role role in System.Enum.GetValues(typeof(OpenWorld.People.Person.Role)))
            {
                foreach ((string said, string _) in Idukki.People.Lines.For(role))
                {
                    Assert.IsNotNull(Idukki.Core.Malayalam.Of(said), said);
                }
            }

            Assert.AreEqual("കുന്നിമണിക്കാവ് വരെ പോകണം.", Idukki.Core.Malayalam.Of("Kunnimanikkavu vare pokanam."));
        }

        [Test]
        public void DamagedSavedKeysAreIgnored()
        {
            _controls.Deserialize(
                "nonsense\nDriving/Throttle|99|<Keyboard>/x\nDriving/NoSuchAction|0|<Keyboard>/x\nDriving/Horn|0|<Keyboard>/j\n"
            );
            Assert.AreEqual("<Keyboard>/j", GameControls.Path(Entry("Horn"), false));
            Assert.AreEqual("<Keyboard>/w", GameControls.Path(Entry("Accelerate"), false));
        }

        [Test]
        public void ChangedKeysSurviveSavingAndLoading()
        {
            _controls.SetKey(Entry("Change view"), false, "<Keyboard>/c");
            string saved = _controls.Serialize();
            var other = new GameControls(false);
            other.Deserialize(saved);
            Assert.AreEqual("<Keyboard>/c", GameControls.Path(other.Rebindable.First(e => e.Label == "Change view"), false));
            other.Asset.Disable();
            UnityEngine.Object.DestroyImmediate(other.Asset);
        }
    }
}
