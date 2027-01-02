using System.Linq;
using Idukki.World;
using NUnit.Framework;
using OpenWorld.Rules.World;
using OpenWorld.Vehicles;
using OpenWorld.World;
using UnityEditor;
using UnityEngine;
using StringComparison = System.StringComparison;

namespace Idukki.Tests
{
    public sealed partial class WorldRulesTests
    {
        /// <summary>The trees of a cell are a run of numbers: that is how those near him are found without going through all (P-0074).</summary>
        [Test]
        public void EveryKindOfGrassFollowsTheGraphicsLevel()
        {
            DetailPrototype[] kinds = _terrain.terrainData.detailPrototypes;
            Assert.IsNotEmpty(kinds);
            Assert.IsTrue(kinds.All(k => k.useDensityScaling), "or every device draws all of it");
        }

        [Test]
        public void CreasesAreAsLargeAsTheyReallyAreOnEveryGarment()
        {
            // A sheet 2 m wide and 1 m high with one picture on it, and a corner drawn out to nothing that must not spoil the measure.
            var sheet = new Mesh
            {
                vertices = new[]
                {
                    new Vector3(0f, 0f),
                    new Vector3(2f, 0f),
                    new Vector3(0f, 1f),
                    new Vector3(2f, 1f),
                    new Vector3(2.1f, 1f),
                },
                uv = new[] { Vector2.zero, Vector2.right, Vector2.up, Vector2.one, new Vector2(1.000001f, 1f) },
                triangles = new[] { 0, 2, 1, 1, 2, 3, 1, 3, 4 },
            };
            Vector2 found = Idukki.Editor.Art.WornCloth.PicturesAMetre(sheet, 0);
            Object.DestroyImmediate(sheet);
            Assert.AreEqual(0.5f, found.x, 1e-3f);
            Assert.AreEqual(1f, found.y, 1e-3f);
        }

        [Test]
        public void EveryTreeLiesInTheRunOfItsCell()
        {
            FarForest forest = _terrain.GetComponentInChildren<FarForest>(true);
            Assert.IsNotNull(forest, "the ground has its far forest");
            TerrainData ground = _terrain.terrainData;
            TreeInstance[] trees = ground.treeInstances;
            int across = TreeCells.Across(ground.size.x);
            Assert.AreEqual(across * across + 1, forest.FirstOfCell.Count);
            Assert.AreEqual(trees.Length, forest.FirstOfCell[across * across], "none is left over");
            for (int cell = 0; cell < across * across; cell++)
            {
                for (int i = forest.FirstOfCell[cell]; i < forest.FirstOfCell[cell + 1]; i++)
                {
                    Vector3 at = Vector3.Scale(trees[i].position, ground.size);
                    Assert.IsTrue(TreeCells.Near(at.x, at.z, cell % across, cell / across, 0.01f), $"tree {i} at {at} in cell {cell}");
                }
            }
        }

        [Test]
        public void PeopleStandOnTheGroundClearOfWallsAndVehicles()
        {
            GameObject root = GameObject.Find("People");
            Assert.IsNotNull(root, "people");
            var people = root.GetComponentsInChildren<OpenWorld.People.Person>(true);
            Physics.SyncTransforms();
            Assert.GreaterOrEqual(people.Length, 4, "drivers, walkers and shopkeepers");
            Assert.GreaterOrEqual(
                people
                    .Select(p =>
                        p.GetComponentsInChildren<SkinnedMeshRenderer>(true)
                            .First(r => r.name.StartsWith("Clothes", StringComparison.Ordinal))
                            .sharedMaterial
                    )
                    .Distinct()
                    .Count(),
                3,
                "they are not all dressed alike"
            ); // also the shirt of a man who has none on just now: some go bare-chested
            if (Start)
            {
                foreach (OpenWorld.People.Person.Role role in System.Enum.GetValues(typeof(OpenWorld.People.Person.Role)))
                {
                    if (role != OpenWorld.People.Person.Role.Police)
                    {
                        Assert.IsTrue(people.Any(p => p.Is == role), "somebody is a " + role); // the police come only when they are called
                    }
                }
            }

            if (Start)
            {
                Assert.IsTrue(people.Any(p => p.Walks), "somebody is walking");
            }

            foreach (var person in people)
            {
                Vector3 at = person.transform.position;
                Collider own = person.GetComponent<Collider>();
                Assert.IsNotNull(own, person.name + ": solid");
                RaycastHit[] under = Physics
                    .RaycastAll(at + Vector3.up * 1.6f, Vector3.down, 6f)
                    .Where(h => h.collider != own && !h.collider.attachedRigidbody)
                    .ToArray();
                Assert.IsNotEmpty(under, $"{person.name} at {at} has no ground under him");
                Assert.Less(Mathf.Abs(under.Max(h => h.point.y) - at.y), 0.9f, $"{person.name} at {at} is far above or below the ground");
                if (person.Does is OpenWorld.People.Person.Habit.Sit or OpenWorld.People.Person.Habit.SitTalk)
                {
                    continue; // he touches the bench he sits on
                }

                Collider[] touching = Physics
                    .OverlapCapsule(at + Vector3.up * 0.6f, at + Vector3.up * 1.5f, 0.2f)
                    .Where(c => c != own && !(c is TerrainCollider))
                    .ToArray();
                Assert.IsEmpty(touching, $"{person.name} at {at} is standing inside {(touching.Length > 0 ? touching[0].name : "")}");
                Assert.That(Idukki.People.Lines.For(person.Is).Length, Is.GreaterThanOrEqualTo(3), person.name + " has things to say");
            }
        }

        /// <summary>Every open shop has a counter one can stand at and a keeper, with a floor under both; no two doors side by side sell the same; neither a
        /// shop's steps nor what stands at a junction reaches onto the tar.</summary>
        [Test]
        public void ShopsAreFittedOutAndNothingOfThemStandsOnTheRoad()
        {
            Physics.SyncTransforms();
            var shops = Object.FindObjectsByType<Shop>();
            if (shops.Length == 0)
            {
                Assert.Ignore("no shops in this square");
            }

            Transform roads = GameObject.Find("Roads").transform;
            var wrong = new System.Collections.Generic.List<string>();
            foreach (Shop s in shops)
            {
                LookAtAShop(s, wrong);
            }
            Transform buildings = GameObject.Find("Buildings").transform;
            int faces = 0;
            foreach (Transform b in buildings)
            {
                bool shop = b.name == "Shop";
                if (!shop && !b.name.StartsWith("Landmark", StringComparison.Ordinal))
                {
                    continue;
                }

                if (!shop)
                {
                    faces++;
                }

                float front = shop ? 4.2f : 1.6f;
                float half = shop ? b.GetComponent<MeshFilter>().sharedMesh.bounds.extents.x - 0.4f : 1.9f;
                for (float x = -half; x <= half; x += half)
                {
                    Vector3 p = b.TransformPoint(new Vector3(x, 0f, front));
                    if (
                        Physics
                            .RaycastAll(p + Vector3.up * 0.9f, Vector3.down, 3f)
                            .Any(h => h.collider.transform.IsChildOf(roads) && h.point.y > p.y - 0.6f)
                    )
                    {
                        wrong.Add($"{b.name} reaches onto the road at {p}");
                        break;
                    }
                }
            }
            Assert.IsEmpty(wrong, $"{wrong.Count} of {shops.Length} shops and {faces} landmarks: " + string.Join("; ", wrong.Take(12)));
        }

        static void LookAtAShop(Shop s, System.Collections.Generic.List<string> wrong)
        {
            foreach (Transform point in new[] { s.Stand, s.Keeper })
            {
                if (
                    !Physics.Raycast(point.position + Vector3.up * 1.2f, Vector3.down, out RaycastHit floor, 1.6f)
                    || Mathf.Abs(floor.point.y - point.position.y) > 0.12f
                )
                {
                    string instead = "nothing";
                    if (floor.collider)
                    {
                        float up = floor.point.y - point.position.y;
                        instead = $"{floor.collider.name} of {floor.collider.transform.root.name} {up:0.00} m up";
                    }

                    wrong.Add($"{s.Trade} at {s.transform.position}: no floor at its {point.name} but {instead}");
                }
            }

            foreach (Transform door in s.transform.parent)
            {
                if (
                    door != s.transform
                    && door.TryGetComponent(out Shop next)
                    && next.Trade == s.Trade
                    && (door.position - s.transform.position).sqrMagnitude < 20f
                )
                {
                    wrong.Add($"two of {s.Trade} side by side at {s.transform.position}");
                }
            }
        }

        [Test]
        public void NobodyStandsOnARoof()
        {
            foreach (var person in Object.FindObjectsByType<OpenWorld.People.Person>(FindObjectsInactive.Include))
            {
                Assert.Less(
                    person.transform.position.y - GroundAt(person.transform.position),
                    1.2f,
                    person.name + " stands high above the ground"
                );
            }
        }

        [Test]
        public void TheSceneHasBirdsToSeeAndToHear()
        {
            var nature = Object.FindAnyObjectByType<Idukki.Audio.NatureSound>();
            Assert.IsNotNull(nature, "nature sound");
            Assert.IsNotNull(nature.Bank, "its recordings");
            var sky = Object.FindAnyObjectByType<Idukki.Nature.BirdLife>();
            Assert.IsNotNull(sky, "bird life");
            Assert.GreaterOrEqual(sky.Kinds.Count, 5, "several kinds of bird in the sky");
            Assert.IsTrue(sky.Kinds.Any(k => k.Soars) && sky.Kinds.Any(k => !k.Soars), "birds that soar and birds that fly across");
            foreach (var kind in sky.Kinds)
            {
                Assert.IsNotNull(kind.Prefab, kind.Name);
                Assert.IsNotNull(kind.Prefab.transform.Find("WingL"), kind.Name + ": left wing");
                Assert.IsNotNull(kind.Prefab.transform.Find("WingR"), kind.Name + ": right wing");
                float span = kind
                    .Prefab.GetComponentsInChildren<MeshRenderer>()
                    .Select(r => r.bounds)
                    .Aggregate(
                        (a, b) =>
                        {
                            a.Encapsulate(b);
                            return a;
                        }
                    )
                    .size.x;
                Assert.That(span, Is.InRange(0.3f, 1.8f), kind.Name + ": wingspan in metres");
            }
        }

        [Test]
        public void AutoRickshawsWaitAtStandsOnTheRoadWithNobodyInThem()
        {
            GameObject stands = GameObject.Find("Auto Stands");
            Assert.IsNotNull(stands, "auto stands");
            VehicleController[] autos = stands.GetComponentsInChildren<VehicleController>(true);
            Transform roads = GameObject.Find("Roads").transform;
            Physics.SyncTransforms();
            if (!Start && autos.Length == 0)
            {
                Assert.Ignore(_place + " is too small for an auto stand");
            }

            Assert.GreaterOrEqual(autos.Length, Enough(4, 3), "one at the start and at least one stand of three");
            if (Start)
            {
                Assert.IsTrue(autos.Any(a => a.name.Contains("start")), "an auto near where the player starts");
            }

            foreach (VehicleController auto in autos)
            {
                Assert.AreEqual(3, auto.GetComponentsInChildren<WheelCollider>().Length, auto.name + ": three wheels");
                Assert.IsFalse(auto.GetComponent<VehicleInput>().enabled, auto.name + ": nobody at the controls");
                Assert.IsNotNull(auto.GetComponent<VehicleCabin>().Steering, auto.name + ": a handlebar to hold");
                RaycastHit[] hits = Physics.RaycastAll(auto.transform.position + Vector3.up * 5f, Vector3.down, 30f);
                Assert.IsTrue(
                    hits.Any(h => h.collider.transform.IsChildOf(roads)),
                    $"{auto.name} at {auto.transform.position} is not standing on a road."
                );
                float ground = hits.Where(h => h.collider.transform.IsChildOf(roads)).Max(h => h.point.y);
                Assert.That(
                    auto.transform.position.y - ground,
                    Is.InRange(0.3f, 0.75f),
                    auto.name + ": set down just above the road, not in it or in the air"
                );
            }
            Transform jeep = Object.FindAnyObjectByType<Idukki.Player.PlayerSession>().Vehicle.transform;
            foreach (VehicleController auto in autos)
            {
                Assert.Greater(Vector3.Distance(auto.transform.position, jeep.position), 4f, auto.name + " is parked on top of the jeep");
            }
        }

        /// <summary>Only what grows in Idukki, and many kinds of it; every tree has its far picture, seen from above too, and its leaves on the one
        /// sheet.</summary>
        [Test]
        public void TheTreesAreThoseOfIdukki()
        {
            string[] grow =
            {
                "Jackfruit",
                "Mango",
                "Anjili",
                "SilverOak",
                "Murikku",
                "Karuna",
                "RedCedar",
                "Teak",
                "Rubber",
                "Eucalyptus",
                "Coconut",
                "Arecanut",
                "Fishtail",
                "Bamboo",
                "Gulmohar",
                "Jacaranda",
                "TulipTree",
                "Konna",
            };
            TerrainData td = _terrain.terrainData;
            var seen = new System.Collections.Generic.HashSet<string>();
            TreePrototype[] kinds = td.treePrototypes;
            foreach (TreeInstance t in td.treeInstances)
            {
                string n = kinds[t.prototypeIndex].prefab.name;
                if (n.StartsWith("PF_Tree_", StringComparison.Ordinal))
                {
                    seen.Add(n.Split('_')[2]);
                }
            }
            foreach (string n in seen)
            {
                CollectionAssert.Contains(grow, n);
            }

            Assert.GreaterOrEqual(seen.Count, 10, string.Join(", ", seen));
            foreach (TreePrototype k in kinds)
            {
                if (k.prefab.name.StartsWith("PF_Tree_", StringComparison.Ordinal))
                {
                    LOD[] far = k.prefab.GetComponent<LODGroup>().GetLODs();
                    bool carriesPepper = far[0].renderers[0].name == "Close";
                    Assert.AreEqual(carriesPepper ? 4 : 3, far.Length, k.prefab.name);
                    var cards = far.Last().renderers[0].GetComponent<MeshFilter>().sharedMesh;
                    Assert.AreEqual(2, cards.triangles.Length / 3, k.prefab.name + ": one card");
                    Material look = far.Last().renderers[0].sharedMaterial;
                    Assert.AreEqual("OpenWorld/FarTree", look.shader.name);
                    Assert.AreEqual(2048, look.GetTexture("_BaseMap").width, "256 views of it");
                    Assert.AreEqual(1024, look.GetTexture("_FacingMap").width);
                    Assert.Greater(cards.bounds.size.y, 3f, k.prefab.name + " is not culled while it is in sight");
                    Assert.AreEqual("OpenWorld/Foliage", far[0].renderers[0].sharedMaterials.Last().shader.name);
                }
            }
        }

        [Test]
        public void OnlyWhatKnowsHowGoesOverSoftlyIntoItsFarShape()
        {
            var faults = new System.Collections.Generic.HashSet<string>();
            foreach (LODGroup group in Object.FindObjectsByType<LODGroup>().Where(g => g.fadeMode == LODFadeMode.CrossFade))
            {
                foreach (Material look in group.GetLODs().SelectMany(l => l.renderers).Where(r => r).SelectMany(r => r.sharedMaterials))
                {
                    if (look && !look.shader.keywordSpace.FindKeyword("LOD_FADE_CROSSFADE").isValid)
                    {
                        faults.Add(group.name + ": " + look.shader.name);
                    }
                }
            }

            CollectionAssert.IsEmpty(faults, "drawn whole while its other shape is there too");
        }

        [Test]
        public void NoTreeGrowsOnARoad()
        {
            Transform roads = GameObject.Find("Roads").transform;
            TerrainData td = _terrain.terrainData;
            TreeInstance[] trees = td.treeInstances;
            Physics.SyncTransforms();
            Assert.Greater(trees.Length, 35000, "The forest is missing.");
            for (int i = 0; i < trees.Length; i += 37) // a sample of about 5,000 plants
            {
                Vector3 p = Vector3.Scale(trees[i].position, td.size) + _terrain.transform.position;
                p.y = GroundAt(p);
                if (Physics.Raycast(p + Vector3.up * 3f, Vector3.down, out RaycastHit hit, 4f))
                {
                    Assert.IsFalse(hit.collider.transform.IsChildOf(roads), $"A plant grows on the road at {p}");
                }
            }
        }
    }
}
