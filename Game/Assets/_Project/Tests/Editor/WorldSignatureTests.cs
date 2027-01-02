using System;
using System.Linq;
using System.Reflection;
using Idukki.Editor.World;
using NUnit.Framework;

namespace Idukki.Tests
{
    /// <summary>The build machine uses an old world again only when this signature is the same, so it has to notice what matters.</summary>
    public sealed class WorldSignatureTests
    {
        static string[] _code;
        static string[] Code => _code ??= WorldSignature.Code(out _, out _).ToArray();

        [Test]
        public void ItIsTheSameEveryTime()
        {
            Assert.AreEqual(WorldSignature.Compute(out _), WorldSignature.Compute(out _));
        }

        [Test]
        public void TheLogNamesTheFilesThatChangedCameOrWent()
        {
            string[] before = { "/a.png 01", "/b c.fbx 02", "/gone.wav 03" };
            string[] now = { "/a.png 01", "/b c.fbx 09", "/new.mat 04" };
            Assert.AreEqual("/b c.fbx, /gone.wav, /new.mat", WorldSignature.Differing(before, now));
            Assert.AreEqual("", WorldSignature.Differing(before, before));
        }

        [Test]
        public void WhatAPlatformDoesWithAPictureIsNoOtherWorld()
        {
            const string Before = "guid: 12\nTextureImporter:\n  aniso: 8\n";
            const string After = "  spriteSheet:\n    sprites: []\n";
            const string One = "  platformSettings:\n  - serializedVersion: 4\n    buildTarget: Standalone\n";
            const string Two = One + "  - serializedVersion: 4\n    buildTarget: iOS\n    maxTextureSize: 1024\n";
            Assert.AreEqual(Before + After, WorldSignature.WithoutPlatforms(Before + One + After));
            Assert.AreEqual(Before + After, WorldSignature.WithoutPlatforms(Before + Two + After));
            Assert.AreEqual(Before + After, WorldSignature.WithoutPlatforms(Before + "  platformSettings: []\n" + After));
        }

        [Test]
        public void ItCoversTheImporterAndTheGameClassesTheImporterFillsIn()
        {
            foreach (
                string must in new[]
                {
                    "Idukki.Planning.GroundShaper",
                    "Idukki.Planning.JunctionBuilder",
                    "Idukki.Editor.World.VegetationPlanter",
                    "Idukki.Editor.World.DamBuilder",
                    "Idukki.Editor.World.OffRoadTrail",
                    "Idukki.Editor.World.Boulders",
                    "Idukki.Editor.Art.AssetImportRules",
                    "OpenWorld.World.StoneField",
                    "OpenWorld.World.WorldTile",
                    "OpenWorld.Vehicles.VehicleController",
                    "Idukki.Combat.Urumi",
                    "OpenWorld.People.Person",
                }
            )
            {
                Assert.IsTrue(Code.Any(l => l.Contains(must)), must + " is part of it");
            }
        }

        [Test]
        public void ADefaultValueInTheGameCounts()
        {
            // The value a serialized field starts with lies in the constructor: the world keeps a copy of it in its scenes.
            Assert.IsTrue(
                Code.Any(l => l.StartsWith("OpenWorld.Vehicles.VehicleController.Void .ctor()", StringComparison.Ordinal)),
                "constructors of the components it places"
            );
        }

        [Test]
        public void HowTheGamePlaysDoesNotCount()
        {
            Assert.IsFalse(
                Code.Any(l => l.StartsWith("OpenWorld.Vehicles.VehicleController.Void FixedUpdate()", StringComparison.Ordinal)),
                "driving"
            );
            Assert.IsFalse(
                Code.Any(l => l.StartsWith("OpenWorld.Rules.Combat.SteelRibbon.Void Step", StringComparison.Ordinal)),
                "the blade"
            );
            Assert.IsFalse(Code.Any(l => l.StartsWith("Idukki.Tests", StringComparison.Ordinal)), "tests");
        }

        static int Twice(int x) => x * 2;

        static int Thrice(int x) => x * 3;

        static float Deep(float x) => UnityEngine.Mathf.Sin(x) + Twice(4);

        [Test]
        public void AnotherNumberOrAnotherFormulaIsAnotherSignature()
        {
            string Of(string name) =>
                WorldSignature.Hash(
                    WorldSignature
                        .From(
                            new MethodBase[] { typeof(WorldSignatureTests).GetMethod(name, BindingFlags.Static | BindingFlags.NonPublic) },
                            out _,
                            out _
                        )
                        .Where(l => !l.StartsWith("type", StringComparison.Ordinal))
                        .Select(l => l.Replace(name, "it"))
                );
            Assert.AreNotEqual(Of(nameof(Twice)), Of(nameof(Thrice)));
            Assert.IsTrue(
                WorldSignature
                    .From(
                        new MethodBase[]
                        {
                            typeof(WorldSignatureTests).GetMethod(nameof(Deep), BindingFlags.Static | BindingFlags.NonPublic),
                        },
                        out _,
                        out _
                    )
                    .Any(l => l.Contains("Int32 Twice(Int32)") && l.Contains("ldc.i4.2")),
                "and what it calls is followed"
            );
        }
    }
}
