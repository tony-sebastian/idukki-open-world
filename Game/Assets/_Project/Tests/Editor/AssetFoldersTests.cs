using System.IO;
using System.Linq;
using NUnit.Framework;

namespace Idukki.Tests
{
    /// <summary>A thing and all that belongs to it lie in one folder (docs/standards/ART.md, "Every new model", line 9).</summary>
    public sealed class AssetFoldersTests
    {
        const string Art = "Assets/_Project/Art/";

        [Test]
        public void EveryThingHasAFolderOfItsOwn(
            [Values("Animals", "Buildings", "Characters", "Props", "Vegetation", "Vehicles")] string kind
        )
        {
            string[] loose = Directory
                .GetFiles(Art + kind)
                .Where(f => !f.EndsWith(".meta", System.StringComparison.Ordinal) && !f.EndsWith(".json", System.StringComparison.Ordinal))
                .ToArray();
            Assert.IsEmpty(loose, $"belongs in {Art}{kind}/<its name>/");
        }

        [Test]
        public void NoOtherKindsOfThingsThanTheseAreMadeUp()
        {
            string[] kinds =
            {
                "Animals",
                "Buildings",
                "Characters",
                "Concept",
                "Effects",
                "Environment",
                "Props",
                "Shaders",
                "Signs",
                "ThirdParty",
                "Vegetation",
                "Vehicles",
            };
            Assert.IsEmpty(
                Directory.GetDirectories(Art).Select(Path.GetFileName).Except(kinds),
                "new kinds are written down in docs/standards/ART.md first"
            );
        }
    }
}
