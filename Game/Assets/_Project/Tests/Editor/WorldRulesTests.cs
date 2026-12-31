using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Idukki.Editor.Build;
using Idukki.Vehicles;
using Idukki.World;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using StringComparison = System.StringComparison;

namespace Idukki.Tests
{
    /// <summary>
    /// The rules the generated world must obey (project skill, "The world must obey physics"), checked on squares the importer wrote: the one the
    /// game starts in and some that differ from it most (a town, a bazaar in the hills). Run the world importer first; without the start square
    /// these tests fail, because a build would fail too. The others are skipped when only the squares round the start were imported.
    /// </summary>
    [TestFixture("Kunnimanikkavu")]
    [TestFixture("Elathottam")]
    [TestFixture("Vadakkumala")]
    [TestFixture("Mazhavilchattam")]
    public sealed class WorldRulesTests
    {
        readonly string _place;
        bool Start => _place == "Kunnimanikkavu";
        Terrain _terrain;

        public WorldRulesTests(string place) => _place = place;

        // How much there must be for a test to mean anything: the town's square, and the others, which have one road through forest. (The map was made small on
        // 2026-12-31: docs/briefs/small-map.md.)
        int Enough(int inTheTown, int elsewhere) => Start ? inTheTown : elsewhere;

        // Elathottam and Vadakkumala lie on one road each, where no other meets it.
        int Junctions => _place is "Kunnimanikkavu" or "Mazhavilchattam" ? 1 : 0;

        [OneTimeSetUp]
        public void OpenGeneratedScene()
        {
            Assert.IsNotEmpty(EditorBuildSettings.scenes, "No scene in the build list: run Idukki > World > Import first.");
            EditorSceneManager.OpenScene(Idukki.Editor.World.WorldImporter.MainScene);
            Vector3 at;
            if (Start)
            {
                at = GameObject.Find("Road Start").transform.position;
            }
            else
            {
                var there = Object.FindObjectsByType<WorldPlace>().FirstOrDefault(w => w.DisplayName == _place);
                Assert.IsNotNull(there, _place + " is on the map");
                at = there.transform.position;
            }
            Idukki.Editor.World.WorldScenes.Around(at, 0f);
            if (Object.FindAnyObjectByType<WorldTile>() == null)
            {
                Assert.IsFalse(Start, "the start square was not imported");
                Assert.Ignore(_place + " was not imported (only the squares round the start)");
            }
            _terrain = Object.FindObjectsByType<Terrain>().First(t => t.name == "Terrain");
        }

        // The strip along the square's edge is shared with a neighbour that is not open here; WholeWorldTests looks at it.
        bool AtTheSeam(Vector3 p)
        {
            Vector3 at = p - _terrain.transform.position;
            float size = _terrain.terrainData.size.x;
            return at.x < 3f || at.z < 3f || at.x > size - 3f || at.z > size - 3f;
        }

        // A junction near the edge is built by one square and reaches up to 60 m into the next. What a test does not find here it looks for once more with the
        // squares
        // next to that point open too, one point after another: all eight round a town at once do not fit into 8 GB.
        void WithTheNeighbours(System.Collections.Generic.IEnumerable<Vector3> points, System.Action<Vector3> look)
        {
            Vector3 middle = _terrain.transform.position + _terrain.terrainData.size * 0.5f;
            try
            {
                foreach (Vector3 p in points)
                {
                    Idukki.Editor.World.WorldScenes.Around(p, 70f);
                    Physics.SyncTransforms();
                    look(p);
                }
            }
            finally
            {
                Idukki.Editor.World.WorldScenes.Around(middle, 0f);
                Resources.UnloadUnusedAssets();
                Physics.SyncTransforms();
                if (!_terrain)
                {
                    _terrain = Object.FindObjectsByType<Terrain>().First(t => t.name == "Terrain");
                }
            }
        }

        static bool OfARoad(Collider c)
        {
            for (Transform t = c.transform; t; t = t.parent)
            {
                if (t.name == "Roads")
                {
                    return true;
                }
            }

            return false;
        }

        float GroundAt(Vector3 p) => _terrain.SampleHeight(p) + _terrain.transform.position.y;

        static Vector3[] WorldVertices(MeshFilter mf) => mf.sharedMesh.vertices.Select(v => mf.transform.TransformPoint(v)).ToArray();

        [Test]
        public void WaterNeverFlowsUphill()
        {
            foreach (MeshFilter mf in GameObject.Find("Water").GetComponentsInChildren<MeshFilter>())
            {
                Vector3[] v = WorldVertices(mf); // a ribbon: vertex pairs from the high end to the low end
                for (int i = 2; i < v.Length; i += 2)
                {
                    Assert.LessOrEqual(v[i].y, v[i - 2].y + 0.002f, $"{mf.name} rises at vertex {i}");
                }
            }
        }

        [Test]
        public void WaterSurfaceIsLevelAcrossItsWidth()
        {
            foreach (MeshFilter mf in GameObject.Find("Water").GetComponentsInChildren<MeshFilter>())
            {
                Vector3[] v = WorldVertices(mf);
                for (int i = 0; i < v.Length; i += Idukki.Editor.World.Rivers.Across)
                {
                    for (int k = 1; k < Idukki.Editor.World.Rivers.Across; k++)
                    {
                        Assert.AreEqual(v[i].y, v[i + k].y, 0.002f, $"{mf.name} tilts sideways at vertex {i}");
                    }
                }
            }
        }

        [Test]
        public void RoadsSitOnTheGround()
        {
            int points = 0;
            int floating = 0;
            float deepest = 0f;
            string where = "";
            string high = "";
            foreach (MeshFilter mf in GameObject.Find("Roads").GetComponentsInChildren<MeshFilter>())
            {
                if (mf.name.StartsWith("Junction", StringComparison.Ordinal))
                {
                    continue;
                }

                Vector3[] v = WorldVertices(mf);
                for (int i = 0; i + 1 < v.Length; i += 2)
                {
                    Vector3 centre = (v[i] + v[i + 1]) * 0.5f;
                    float gap = centre.y - GroundAt(centre);
                    points++;
                    if (gap > 0.6f)
                    {
                        floating++;
                        if (floating % 400 == 1)
                        {
                            high += $" {mf.name} {centre} is {gap:0.00} m up;";
                        }
                    } // bridges are allowed to be above the ground, so this is counted, not forbidden
                    if (gap < deepest)
                    {
                        deepest = gap;
                        where = $"{mf.name} at {centre}";
                    }
                }
            }
            Assert.Greater(points, Enough(2000, 700), "Too few road points: the road network is missing.");
            Assert.Less(
                floating / (float)points,
                0.03f,
                $"More than 3% of road points are above the ground ({floating} of {points}), for instance:{high}"
            );
            Assert.Greater(deepest, -0.35f, "A road is buried under the terrain: " + where);
        }

        // The ground lies under a junction's tarmac everywhere, not only under its middle: on a hill the surface falls away from
        // the centre and earth cut to the centre's height shows through the lower side.
        [Test]
        public void NoGroundShowsThroughAJunction()
        {
            int points = 0;
            int through = 0;
            float worst = 0f;
            string where = "";
            foreach (MeshFilter mf in GameObject.Find("Roads").GetComponentsInChildren<MeshFilter>())
            {
                if (!mf.name.StartsWith("Junction", StringComparison.Ordinal))
                {
                    continue;
                }

                Vector3[] v = WorldVertices(mf);
                int[] tri = mf.sharedMesh.triangles;
                for (int i = 0; i < tri.Length; i += 3)
                {
                    Vector3 p = (v[tri[i]] + v[tri[i + 1]] + v[tri[i + 2]]) / 3f;
                    if (AtTheSeam(p))
                    {
                        continue;
                    }

                    float above = GroundAt(p) - p.y;
                    points++;
                    if (above > 0.01f)
                    {
                        through++;
                        if (above > worst)
                        {
                            worst = above;
                            where = $"{mf.name} at {p}";
                        }
                    }
                }
            }
            Assert.Greater(points, Junctions * 1200 - 1, "junction surfaces");
            Assert.AreEqual(
                0,
                through,
                $"{through} of {points} points on junctions have ground above the tarmac; worst {worst:0.00} m, {where}"
            );
        }

        // No earth on the tarmac: across the whole width of every road strip, at every sample and along the fold between one
        // sample and the next (a strip is two triangles between samples), the ground is under the surface.
        [Test]
        public void NoGroundShowsThroughARoad()
        {
            int points = 0;
            int through = 0;
            float worst = 0f;
            string where = "";
            string places = "";
            Vector3 last = Vector3.one * -99f;
            foreach (MeshFilter mf in GameObject.Find("Roads").GetComponentsInChildren<MeshFilter>())
            {
                if (mf.name.StartsWith("Junction", StringComparison.Ordinal))
                {
                    continue;
                }

                Vector3[] v = WorldVertices(mf); // a ribbon: left and right edge at each sample
                for (int i = 0; i + 3 < v.Length; i += 2)
                {
                    foreach (float across in new[] { 0.04f, 0.25f, 0.5f, 0.75f, 0.96f })
                    {
                        foreach (Vector3 p in new[] { Vector3.Lerp(v[i], v[i + 1], across), Vector3.Lerp(v[i + 1], v[i + 2], across) })
                        {
                            if (AtTheSeam(p))
                            {
                                continue;
                            }

                            float above = GroundAt(p) - p.y;
                            points++;
                            if (above > 0.01f)
                            {
                                through++;
                                if (above > worst)
                                {
                                    worst = above;
                                    where = $"{mf.name} at {p}";
                                }
                                if ((p - last).magnitude > 12f && places.Length < 900)
                                {
                                    places += $" ({p.x:0}, {p.z:0}) {above:0.00} m at {across:0.00} across;";
                                    last = p;
                                }
                            }
                        }
                    }
                }
            }
            Assert.Greater(points, Enough(20000, 6000), "road surface points");
            Assert.AreEqual(
                0,
                through,
                $"{through} of {points} points on roads have ground above the tarmac; worst {worst:0.00} m, {where}. Places:{places}"
            );
        }

        [Test]
        public void RoadsHaveALevelCrossSection()
        {
            foreach (MeshFilter mf in GameObject.Find("Roads").GetComponentsInChildren<MeshFilter>())
            {
                if (mf.name.StartsWith("Junction", StringComparison.Ordinal))
                {
                    continue;
                }

                Vector3[] v = WorldVertices(mf);
                for (int i = 0; i + 1 < v.Length; i += 2)
                {
                    Assert.AreEqual(v[i].y, v[i + 1].y, 0.002f, $"{mf.name} is banked at vertex {i}");
                }
            }
        }

        [Test]
        public void BuildingsStandOnLevelGround()
        {
            Transform root = GameObject.Find("Buildings").transform;
            Assert.Greater(root.childCount, Enough(60, 2));
            foreach (Transform b in root)
            {
                float min = float.MaxValue;
                float max = float.MinValue;
                foreach (
                    Vector3 o in new[]
                    {
                        new Vector3(2.5f, 0, 2.5f),
                        new Vector3(-2.5f, 0, 2.5f),
                        new Vector3(2.5f, 0, -2.5f),
                        new Vector3(-2.5f, 0, -2.5f),
                    }
                )
                {
                    float g = GroundAt(b.position + o);
                    min = Mathf.Min(min, g);
                    max = Mathf.Max(max, g);
                }
                Assert.Less(max - min, 0.6f, $"{b.name} at {b.position} stands on a slope");
            }
        }

        [Test]
        public void TheTestStretchIsOnARoad()
        {
            Transform jeep = GameObject.Find("Road Start").transform;
            if (!Start)
            {
                Assert.Ignore("only in the start square");
            }

            Transform roads = GameObject.Find("Roads").transform;
            Physics.SyncTransforms();
            RaycastHit[] hits = Physics.RaycastAll(jeep.position + Vector3.up * 5f, Vector3.down, 30f);
            Assert.IsTrue(hits.Any(h => h.collider.transform.IsChildOf(roads)), "There is no road under the jeep's starting point.");
        }

        [Test]
        public void PeopleStandOnTheGroundClearOfWallsAndVehicles()
        {
            GameObject root = GameObject.Find("People");
            Assert.IsNotNull(root, "people");
            var people = root.GetComponentsInChildren<Idukki.People.Person>(true);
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
                foreach (Idukki.People.Person.Role role in System.Enum.GetValues(typeof(Idukki.People.Person.Role)))
                {
                    if (role != Idukki.People.Person.Role.Police)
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
                if (person.Does is Idukki.People.Person.Habit.Sit or Idukki.People.Person.Habit.SitTalk)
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

        [Test]
        public void NobodyStandsOnARoof()
        {
            foreach (var person in Object.FindObjectsByType<Idukki.People.Person>(FindObjectsInactive.Include))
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

        [Test]
        public void TerrainsStayWithinTheGroundLayerLimit()
        {
            foreach (Terrain t in Object.FindObjectsByType<Terrain>())
            {
                Assert.LessOrEqual(t.terrainData.terrainLayers.Length, ShaderStripping.MaxTerrainLayers, t.name);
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
                    Assert.AreEqual(3, far.Length, k.prefab.name);
                    var cards = far[2].renderers[0].GetComponent<MeshFilter>().sharedMesh;
                    Assert.AreEqual(2, cards.triangles.Length / 3, k.prefab.name + ": one card");
                    Material look = far[2].renderers[0].sharedMaterial;
                    Assert.AreEqual("Idukki/FarTree", look.shader.name);
                    Assert.AreEqual(2048, look.GetTexture("_BaseMap").width, "256 views of it");
                    Assert.AreEqual(1024, look.GetTexture("_FacingMap").width);
                    Assert.Greater(cards.bounds.size.y, 3f, k.prefab.name + " is not culled while it is in sight");
                    Assert.AreEqual("Idukki/Foliage", far[0].renderers[0].sharedMaterials.Last().shader.name);
                }
            }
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

        /// <summary>Walls, guard stones and drains stand beside the tar of every road, not on it, and in no house.</summary>
        [Test]
        public void NothingBesideTheRoadStandsOnIt()
        {
            GameObject side = GameObject.Find("Roadside");
            if (!side)
            {
                Assert.Ignore("nothing stands beside the roads of this square");
            }

            Transform roads = GameObject.Find("Roads").transform;
            Physics.SyncTransforms();
            int points = 0;
            int on = 0;
            string where = "";
            foreach (MeshFilter mf in side.GetComponentsInChildren<MeshFilter>())
            {
                bool drain = mf.name == "Covered Drain";
                Vector3[] v = WorldVertices(mf);
                for (int i = 0; i < v.Length; i += 7)
                {
                    points++;
                    foreach (RaycastHit hit in Physics.RaycastAll(v[i] + Vector3.up * 4f, Vector3.down, 7f))
                    {
                        if (hit.collider.transform.IsChildOf(roads) && Mathf.Abs(hit.point.y - v[i].y) < 3f)
                        {
                            on++;
                            if (where.Length < 600)
                            {
                                where += $" {mf.name} at {v[i]};";
                            }

                            break;
                        }
                    }
                }
            }
            Assert.Greater(points, 50);
            Assert.Less(on, points / 400f + 1f, $"{on} of {points} points stand on tar:{where}");
        }

        [Test]
        public void RoadsCrossWaterOnBridges()
        {
            Transform bridges = GameObject.Find("Bridges").transform;
            if (_place == "Elathottam")
            {
                Assert.Ignore("no road crosses water in this square");
            }

            Assert.GreaterOrEqual(bridges.childCount, 1, "Most water crossings have no bridge.");
            foreach (Transform b in bridges)
            {
                Bounds bounds = b.GetComponent<MeshRenderer>().bounds;
                float lowest = float.MaxValue; // somewhere under the deck there must be a channel
                for (int ix = 0; ix <= 8; ix++)
                {
                    for (int iz = 0; iz <= 8; iz++)
                    {
                        lowest = Mathf.Min(
                            lowest,
                            GroundAt(
                                new Vector3(
                                    Mathf.Lerp(bounds.min.x, bounds.max.x, ix / 8f),
                                    0f,
                                    Mathf.Lerp(bounds.min.z, bounds.max.z, iz / 8f)
                                )
                            )
                        );
                    }
                }

                Assert.Less(lowest, bounds.max.y - 1.5f, $"{b.name}: the channel under the deck is filled in");
            }
        }

        [Test]
        public void BridgeDecksStandClearOfTheWater()
        {
            MeshFilter[] water = GameObject.Find("Water").GetComponentsInChildren<MeshFilter>();
            foreach (Transform b in GameObject.Find("Bridges").transform)
            {
                Bounds bounds = b.GetComponent<MeshRenderer>().bounds;
                float nearest = float.MaxValue;
                float level = 0f;
                foreach (MeshFilter mf in water)
                {
                    foreach (Vector3 p in WorldVertices(mf))
                    {
                        float d = (new Vector2(p.x, p.z) - new Vector2(bounds.center.x, bounds.center.z)).sqrMagnitude;
                        if (d < nearest)
                        {
                            nearest = d;
                            level = p.y;
                        }
                    }
                }

                Assert.Greater(bounds.max.y - level, 1.2f, $"{b.name}: the deck is in the water");
            }
        }

        [Test]
        public void EveryRoadIsPavedAlongItsWholeLength()
        {
            // A point on the centre line of every road every two metres. Under each there must be tarmac, at about the height the road is
            // meant to have. A junction built wrongly leaves holes; this is the test that finds them.
            Physics.SyncTransforms();
            Transform roads = GameObject.Find("Roads").transform;
            var samples = roads.GetComponent<Idukki.World.RoadSamples>();
            Assert.IsNotNull(samples, "road samples");
            Assert.Greater(samples.Points.Length, Enough(2000, 700), "the roads' centre lines");
            int holes = 0;
            int off = 0;
            string first = "";
            var missing = new System.Collections.Generic.List<Vector3>();
            foreach (Vector3 p in samples.Points)
            {
                if (AtTheSeam(p))
                {
                    continue;
                }

                float best = float.MaxValue;
                foreach (RaycastHit h in Physics.RaycastAll(p + Vector3.up * 4f, Vector3.down, 8f))
                {
                    if (h.collider.transform.IsChildOf(roads))
                    {
                        best = Mathf.Min(best, Mathf.Abs(h.point.y - p.y));
                    }
                }

                if (best == float.MaxValue)
                {
                    missing.Add(p);
                }
                else if (best > 0.45f)
                {
                    off++;
                    if (first.Length == 0)
                    {
                        first = $"surface {best:0.00} m from the road's height at {p}";
                    }
                }
            }
            int all = samples.Points.Length;
            if (missing.Count > 0)
            {
                WithTheNeighbours(missing, p =>
                {
                    if (!Physics.RaycastAll(p + Vector3.up * 4f, Vector3.down, 8f).Any(h => OfARoad(h.collider)))
                    {
                        holes++;
                        first = $" hole at {p};" + (first.Length < 400 ? first : "");
                    }
                });
            }

            Assert.Less(holes, 3, $"{holes} of {all} centre-line points have no tarmac under them; {first}");
            Assert.Less(off, all / 100, $"{off} points have the surface far from the road's own height; {first}");
        }

        // Junctions are one surface through the cut-back ends of their roads, so two things must hold: the rim of every junction
        // lies exactly on the ends of the road strips it joins, and wherever two road surfaces do still lie over each other (roads
        // running side by side) there is no step between them.
        [Test]
        public void RoadsThatMeetHaveNoStepBetweenThem()
        {
            // Where two road surfaces overlap on the map and are within a metre of each other in height they are meant to be one
            // surface (a join); further apart they are separate levels (hairpin legs) and are not this test's business.
            Physics.SyncTransforms();
            Transform roads = GameObject.Find("Roads").transform;
            int joins = 0;
            int steps = 0;
            string worst = "";
            string places = "";
            float worstGap = 0f;
            foreach (MeshFilter road in roads.GetComponentsInChildren<MeshFilter>())
            {
                Vector3[] v = WorldVertices(road);
                for (int i = 0; i < v.Length; i += 5)
                {
                    float lo = float.MaxValue;
                    float hi = float.MinValue;
                    int surfaces = 0;
                    foreach (RaycastHit h in Physics.RaycastAll(v[i] + Vector3.up * 3f, Vector3.down, 6f))
                    {
                        if (h.collider.transform.IsChildOf(roads))
                        {
                            surfaces++;
                            lo = Mathf.Min(lo, h.point.y);
                            hi = Mathf.Max(hi, h.point.y);
                        }
                    }

                    if (surfaces < 2 || hi - lo >= 1f)
                    {
                        continue;
                    }

                    joins++;
                    if (hi - lo > 0.15f)
                    {
                        steps++;
                        if (hi - lo > worstGap)
                        {
                            worstGap = hi - lo;
                            worst = $"{road.name} at {v[i]}";
                        }
                        if (places.Length < 1200)
                        {
                            places += $" [{hi - lo:0.00} m at east {v[i].x:0}, north {v[i].z:0}:";
                            foreach (RaycastHit h in Physics.RaycastAll(v[i] + Vector3.up * 3f, Vector3.down, 6f))
                            {
                                if (h.collider.transform.IsChildOf(roads))
                                {
                                    places += $" {h.collider.name} {h.point.y:0.00}";
                                }
                            }

                            places += "]";
                        }
                    }
                }
            }
            // Known and recorded (docs/BACKLOG.md, 10b): none where the game starts; in the towns, where many roads run close together, some are left. The
            // limits hold the line; lower them as they go.
            int allowed = _place switch
            {
                _ => 1,
            };
            Debug.Log(
                $"IDUKKI_ROAD_STEPS {steps} of {joins} points where road surfaces overlap have a step over 15 cm; worst {worstGap:0.00} "
                    + $"m, {worst}. All of them:{places}"
            );
            Assert.Less(
                steps,
                allowed,
                $"{steps} of {joins} points where road surfaces overlap have a step over 15 cm; worst {worstGap:0.00} m, {worst}"
            );
            // A road strip that ends at a junction built as one surface ends exactly on that junction's rim: the two corners of the
            // strip's end are corners of the junction, to the centimetre, so there is neither a gap nor an overlap along the seam.
            var junctions = new List<MeshFilter>();
            var strips = new List<MeshFilter>();
            foreach (MeshFilter mf in roads.GetComponentsInChildren<MeshFilter>())
            {
                if (mf.name == "Junction")
                {
                    junctions.Add(mf);
                }
                else if (!mf.name.StartsWith("Junction", StringComparison.Ordinal))
                {
                    strips.Add(mf);
                }
            }
            int ends = 0;
            int loose = 0;
            string where = "";
            foreach (MeshFilter strip in strips)
            {
                Vector3[] v = strip.sharedMesh.vertices;
                if (v.Length < 4)
                {
                    continue;
                }

                foreach (int k in new[] { 0, 1, v.Length - 2, v.Length - 1 })
                {
                    bool near = false;
                    bool met = false;
                    foreach (MeshFilter junction in junctions)
                    {
                        Bounds b = junction.sharedMesh.bounds;
                        b.Expand(new Vector3(0.1f, 2f, 0.1f));
                        if (!b.Contains(v[k]))
                        {
                            continue;
                        }

                        near = true;
                        foreach (Vector3 q in junction.sharedMesh.vertices)
                        {
                            if ((q - v[k]).sqrMagnitude < 0.03f * 0.03f)
                            {
                                met = true;
                                break;
                            }
                        }

                        if (met)
                        {
                            break;
                        }
                    }
                    if (!near)
                    {
                        continue;
                    }

                    ends++;
                    if (!met)
                    {
                        loose++;
                        if (where.Length < 200)
                        {
                            where += $" {strip.name} {v[k]}";
                        }
                    }
                }
            }
            Assert.GreaterOrEqual(junctions.Count, Junctions, "junctions built as one surface");
            Assert.GreaterOrEqual(ends, junctions.Count * 3, "road strips that end at those junctions");
            Assert.Less(
                loose,
                Mathf.Max(4, ends / 25),
                $"{loose} of {ends} corners of road strips at a junction are not on the junction's rim:{where}"
            );
        }

        // What a driver feels: along the middle of every road, over junctions too, the slope of the tar never changes suddenly.
        [Test]
        public void EveryRoadIsSmoothToDriveAlong()
        {
            Physics.SyncTransforms();
            Transform roads = GameObject.Find("Roads").transform;
            Vector3[] p = roads.GetComponent<RoadSamples>().Points;
            var bends = new System.Collections.Generic.List<(float bend, Vector3 at)>();
            float Top(Vector3 at)
            {
                float best = float.NaN;
                float near = 0.6f;
                foreach (RaycastHit h in Physics.RaycastAll(at + Vector3.up * 3f, Vector3.down, 6f))
                {
                    if (h.collider.transform.IsChildOf(roads) && Mathf.Abs(h.point.y - at.y) < near)
                    {
                        near = Mathf.Abs(h.point.y - at.y);
                        best = h.point.y;
                    }
                }

                return best;
            }
            float Flat(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;
            var y = new float[p.Length];
            for (int i = 0; i < p.Length; i++)
            {
                y[i] = Top(p[i]);
            }

            for (int i = 1; i + 1 < p.Length; i++)
            {
                float a = Flat(p[i - 1], p[i]);
                float b = Flat(p[i], p[i + 1]);
                if (a > 2.5f || b > 2.5f || a < 1.2f || b < 1.2f || float.IsNaN(y[i - 1]) || float.IsNaN(y[i]) || float.IsNaN(y[i + 1]))
                {
                    continue;
                }
                // Straight ahead, as a wheel feels it: going round a sharp corner on a slope a road's own line turns from uphill to downhill without any crest
                // in the tar.
                float bend = Mathf.Abs((y[i + 1] - y[i]) / b - (y[i] - y[i - 1]) / a);
                if (
                    bend > 0.06f
                    && Vector2.Angle(
                        new Vector2(p[i].x - p[i - 1].x, p[i].z - p[i - 1].z),
                        new Vector2(p[i + 1].x - p[i].x, p[i + 1].z - p[i].z)
                    ) > 12f
                )
                {
                    Vector3 ahead = p[i + 1] - p[i - 1];
                    ahead.y = 0f;
                    ahead = ahead.normalized * 2f;
                    float before = Top(p[i] - ahead);
                    float after = Top(p[i] + ahead);
                    if (!float.IsNaN(before) && !float.IsNaN(after))
                    {
                        bend = Mathf.Abs(after + before - 2f * y[i]) / 2f;
                    }
                }
                bends.Add((bend, p[i]));
            }
            bends.Sort((u, w) => w.bend.CompareTo(u.bend));
            int rough = bends.FindIndex(b => b.bend < 0.06f);
            string worst = "";
            for (int i = 0; i < Mathf.Min(12, bends.Count); i++)
            {
                worst += $" [{bends[i].bend:0.000} at east {bends[i].at.x:0}, north {bends[i].at.z:0} {Names(bends[i].at)}]";
            }

            string Names(Vector3 at)
            {
                string n = "";
                foreach (RaycastHit h in Physics.RaycastAll(at + Vector3.up * 3f, Vector3.down, 6f))
                {
                    n += h.collider.name + " " + (h.point.y - at.y).ToString("0.00", CultureInfo.InvariantCulture) + ",";
                }

                return n;
            }
            Debug.Log(
                $"IDUKKI_RIDE {_place}: {rough} of {bends.Count} points where the slope changes by more than 6% within 2 m; the worst:{worst}"
            );
            Assert.Greater(bends.Count, Enough(2000, 700));
            Assert.Less(rough, bends.Count / 300, "sudden changes of slope" + worst);
            Assert.Less(
                bends[0].bend,
                0.12f,
                "the sharpest: a steep lane may meet a road with a crest or dip of some 17 m radius, no less" + worst
            );
        }

        [Test]
        public void TheMainRoadIsPainted()
        {
            GameObject markings = GameObject.Find("Road Markings");
            Assert.IsNotNull(markings, "road markings");
            Assert.Greater(markings.transform.childCount, Enough(5, 2), "centre and edge lines along the main road");
            Physics.SyncTransforms();
            var beyond = new System.Collections.Generic.List<(string name, Vector3 at)>();
            foreach (MeshFilter line in markings.GetComponentsInChildren<MeshFilter>()) // paint lies on a road or a bridge deck: not in the air, not buried
            {
                Vector3 v = line.transform.TransformPoint(line.sharedMesh.vertices[0]);
                if (!Physics.Raycast(v + Vector3.up * 0.5f, Vector3.down, out RaycastHit hit, 1.5f))
                {
                    beyond.Add((line.name, v));
                    continue;
                }
                if (hit.distance - 0.5f < -0.02f || hit.distance - 0.5f > 0.15f)
                {
                    beyond.Add((line.name, v));
                }
            }
            if (beyond.Count > 0)
            {
                WithTheNeighbours(beyond.Select(b => b.at), v =>
                {
                    if (
                        Physics.Raycast(v + Vector3.up * 0.5f, Vector3.down, out RaycastHit hit, 1.5f)
                        && hit.distance - 0.5f >= -0.02f
                        && hit.distance - 0.5f <= 0.15f
                    )
                    {
                        return;
                    }

                    string name = beyond.First(b => b.at == v).name;
                    string all = "";
                    foreach (RaycastHit h in Physics.RaycastAll(v + Vector3.up * 5f, Vector3.down, 12f))
                    {
                        all += $" {h.collider.name}@{h.point.y:0.00}";
                    }

                    Assert.Fail($"{name} at {v}: the paint does not lie on a road. Everything on that vertical:{all}");
                });
            }
        }

        [Test]
        public void TheSunRisesInTheEastStandsHighAtNoonAndSetsInTheWest()
        {
            Assert.Less(Mathf.Abs(Daylight.Elevation(6.5f)), 6f, "sunrise");
            Assert.Greater(Daylight.SunAt(7f).x, 0.8f, "in the east");
            Assert.Less(Daylight.SunAt(17.5f).x, -0.8f, "in the west");
            Assert.That(Daylight.Elevation(Daylight.SolarNoon), Is.InRange(60f, 80f), "high at noon");
            Assert.Less(Daylight.SunAt(12.35f).z, 0f, "from the south in winter");
            Assert.Less(Daylight.Elevation(0f), -40f);
            var noon = new Daylight.Look
            {
                Sun = Color.white,
                Sky = new Color(.9f, .9f, .95f),
                Horizon = new Color(.7f, .7f, .72f),
                Ground = new Color(.4f, .38f, .26f),
                Haze = new Color(.46f, .5f, .6f),
                Strength = 1f,
                Shadow = 0.92f,
                Thick = 1f,
            };
            float last = -1f;
            for (float h = 4.8f; h <= 11f; h += 0.1f)
            {
                float now = Daylight.LookAt(h, noon).Sky.grayscale;
                Assert.GreaterOrEqual(now, last - 1e-4f, "the morning only gets lighter, at " + h);
                last = now;
            }
            for (float h = 0f; h < 24f; h += 0.25f)
            {
                Daylight.Look l = Daylight.LookAt(h, noon);
                Assert.Greater(l.Sky.grayscale, 0.03f, "never quite black, at " + h);
                if (Daylight.Elevation(h) < -9f && Daylight.Elevation(h) > -80f && h is > 20f or < 4f)
                {
                    Assert.Greater(l.Strength, 0.05f, "the moon is up, at " + h);
                }
            }
        }

        [Test]
        public void TheSceneHasWhatTheGameNeeds()
        {
            Assert.IsNotNull(Camera.main, "main camera");
            Assert.IsNotNull(Object.FindAnyObjectByType<VehicleController>(), "vehicle");
            Assert.IsNotNull(Object.FindAnyObjectByType<EnvironmentLighting>(), "sky light");
            Assert.IsNotNull(RenderSettings.sun, "sun");
            var hud = Object.FindAnyObjectByType<Idukki.UI.Hud>();
            Assert.IsNotNull(hud, "HUD");
            Assert.IsNotNull(hud.Map, "minimap picture");
            Assert.IsNotNull(Object.FindAnyObjectByType<Idukki.UI.PauseMenu>(), "pause menu");
            Assert.IsNotNull(Object.FindAnyObjectByType<Idukki.Player.PlayerHealth>(), "player health");
            Assert.IsNotNull(Object.FindAnyObjectByType<Idukki.Player.PlayerSession>(), "player");
            Assert.IsNotNull(Object.FindAnyObjectByType<Idukki.Audio.GameAudio>(), "game audio");
            var voice = Object.FindAnyObjectByType<Idukki.Audio.VehicleAudio>();
            Assert.IsNotNull(voice, "vehicle sound");
            Assert.IsNotNull(voice.GetComponent<AudioSource>().outputAudioMixerGroup, "vehicle sound is routed to a mixer group");
            foreach (var v in Object.FindObjectsByType<Idukki.Audio.VehicleAudio>())
            {
                Assert.IsNotNull(v.Bank, v.transform.root.name + " has its recorded sounds");
            }

            foreach (var doc in Object.FindObjectsByType<UnityEngine.UIElements.UIDocument>())
            {
                Assert.IsNotNull(doc.panelSettings, doc.name + " panel");
                Assert.IsNotNull(doc.visualTreeAsset, doc.name + " layout");
            }
        }
    }
}
