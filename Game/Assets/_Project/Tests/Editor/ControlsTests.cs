using System.Linq;
using Idukki.Controls;
using NUnit.Framework;

namespace Idukki.Tests
{
    /// <summary>Key bindings: sensible defaults, no key doing two things, and changes that can be undone.</summary>
    public sealed class ControlsTests
    {
        GameControls _controls;

        [SetUp] public void Make() => _controls = new GameControls(false);
        [TearDown] public void Dispose() { _controls.Asset.Disable(); UnityEngine.Object.DestroyImmediate(_controls.Asset); }

        GameControls.Entry Entry(string label) => _controls.Rebindable.First(e => e.Label == label);

        [Test] public void DrivingStartsOnWasdAndTheArrowKeys()
        {
            Assert.AreEqual("<Keyboard>/w", GameControls.Path(Entry("Accelerate"), false)); Assert.AreEqual("<Keyboard>/upArrow", GameControls.Path(Entry("Accelerate"), true));
            Assert.AreEqual("<Keyboard>/s", GameControls.Path(Entry("Brake and reverse"), false)); Assert.AreEqual("<Keyboard>/a", GameControls.Path(Entry("Steer left"), false));
            Assert.AreEqual("<Keyboard>/d", GameControls.Path(Entry("Steer right"), false)); Assert.AreEqual("<Keyboard>/space", GameControls.Path(Entry("Handbrake"), false));
        }

        [Test] public void NoKeyDoesTwoThingsByDefault()
        {
            var used = _controls.Rebindable.SelectMany(e => new[] { GameControls.Path(e, false), GameControls.Path(e, true) }).Where(p => p.Length > 0).ToList();
            Assert.AreEqual(used.Count, used.Distinct().Count());
        }

        [Test] public void AKeyCanBeChanged()
        {
            _controls.SetKey(Entry("Horn"), false, "<Keyboard>/g");
            Assert.AreEqual("<Keyboard>/g", GameControls.Path(Entry("Horn"), false)); Assert.AreEqual("G", GameControls.KeyName(Entry("Horn"), false));
        }

        [Test] public void TakingAnotherActionsKeySwapsTheTwo()
        {
            _controls.SetKey(Entry("Horn"), false, "<Keyboard>/w");
            Assert.AreEqual("<Keyboard>/w", GameControls.Path(Entry("Horn"), false)); Assert.AreEqual("<Keyboard>/h", GameControls.Path(Entry("Accelerate"), false));
        }

        [Test] public void AnEmptySecondKeyCanBeFilledAndSaysSoUntilThen()
        {
            Assert.AreEqual("Not set", GameControls.KeyName(Entry("Handbrake"), true));
            _controls.SetKey(Entry("Handbrake"), true, "<Keyboard>/b"); Assert.AreEqual("B", GameControls.KeyName(Entry("Handbrake"), true));
        }

        [Test] public void ResetBringsBackTheShippedKeys()
        {
            _controls.SetKey(Entry("Horn"), false, "<Keyboard>/w"); _controls.ResetToDefaults();
            Assert.AreEqual("<Keyboard>/h", GameControls.Path(Entry("Horn"), false)); Assert.AreEqual("<Keyboard>/w", GameControls.Path(Entry("Accelerate"), false));
        }

        [Test] public void DamagedSavedKeysAreIgnored()
        {
            _controls.Deserialize("nonsense\nThrottle|99|<Keyboard>/x\nNoSuchAction|0|<Keyboard>/x\nHorn|0|<Keyboard>/j\n");
            Assert.AreEqual("<Keyboard>/j", GameControls.Path(Entry("Horn"), false)); Assert.AreEqual("<Keyboard>/w", GameControls.Path(Entry("Accelerate"), false));
        }

        [Test] public void ChangedKeysSurviveSavingAndLoading()
        {
            _controls.SetKey(Entry("Change view"), false, "<Keyboard>/c"); string saved = _controls.Serialize();
            var other = new GameControls(false); other.Deserialize(saved);
            Assert.AreEqual("<Keyboard>/c", GameControls.Path(other.Rebindable.First(e => e.Label == "Change view"), false));
            other.Asset.Disable(); UnityEngine.Object.DestroyImmediate(other.Asset);
        }
    }
}
