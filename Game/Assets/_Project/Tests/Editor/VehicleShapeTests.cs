using System.Linq;
using NUnit.Framework;
using OpenWorld.Rules.Vehicles;
using UnityEditor;
using UnityEngine;

namespace Idukki.Tests
{
    /// <summary>What one feels of a vehicle is what one sees of it (P-0144).</summary>
    public sealed class VehicleShapeTests
    {
        const string Made = "Assets/_Project/Generated/Vehicles/PF_Vehicle_";
        const float Near = 0.03f;

        static readonly (string Prefab, string Model)[] s_closed = { ("Jeep_A", "MahindraMajor"), ("Auto_A", "BajajRE") };

        static GameObject Stand(string name) => Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Made + name + ".prefab"));

        static Collider[] Shells(GameObject it) => it.GetComponents<Collider>();

        [Test]
        public void Nothing_of_it_is_felt_outside_what_is_seen([ValueSource(nameof(s_closed))] (string Prefab, string Model) which)
        {
            GameObject it = Stand(which.Prefab);
            try
            {
                Bounds seen = it.GetComponentsInChildren<Renderer>().Select(r => r.bounds).Aggregate(Both);
                seen.Expand(2f * Near);
                Collider[] shells = Shells(it);
                Assert.That(shells.Length, Is.InRange(4, 14), "shells");
                foreach (Collider shell in shells)
                {
                    Assert.That(shell, Is.InstanceOf<MeshCollider>());
                    Assert.That(seen.Contains(shell.bounds.min) && seen.Contains(shell.bounds.max), $"{shell.bounds} in {seen}");
                }
            }
            finally
            {
                Object.DestroyImmediate(it);
            }
        }

        [Test]
        public void Shells_do_not_change_how_it_drives([ValueSource(nameof(s_closed))] (string Prefab, string Model) which)
        {
            GameObject it = Stand(which.Prefab);
            try
            {
                var body = it.GetComponent<Rigidbody>();
                float mass = VehicleSpec.ByModel(which.Model).MassKg;
                Assert.That(body.automaticInertiaTensor, Is.False);
                Assert.That(body.mass, Is.EqualTo(mass).Within(0.5f));
                float[] each = new[] { body.inertiaTensor.x, body.inertiaTensor.y, body.inertiaTensor.z }
                    .Select(t => t / mass)
                    .OrderBy(t => t)
                    .ToArray();
                Assert.That(each[0], Is.InRange(0.1f, 0.9f), "round its length");
                Assert.That(each[2], Is.InRange(0.5f, 2.6f), "over its nose or round its height");
            }
            finally
            {
                Object.DestroyImmediate(it);
            }
        }

        [Test]
        public void The_jeep_has_no_corner_in_the_air_before_its_wing()
        {
            GameObject it = Stand("Jeep_A");
            try
            {
                Physics.SyncTransforms();
                var corner = new Vector3(0.82f, 0.45f, 1.66f); // of the box it had
                float gap = Shells(it).Min(s => Vector3.Distance(s.ClosestPoint(corner), corner));
                Assert.That(gap, Is.GreaterThan(0.06f));
            }
            finally
            {
                Object.DestroyImmediate(it);
            }
        }

        [Test]
        public void The_motorcycle_ends_where_its_wheels_end()
        {
            GameObject it = Stand("Motorcycle_A");
            try
            {
                Physics.SyncTransforms();
                Bounds felt = Shells(it).Select(s => s.bounds).Aggregate(Both);
                Assert.That(felt.max.z, Is.InRange(0.98f, 1.10f));
                Assert.That(felt.min.z, Is.InRange(-1.10f, -0.98f));
            }
            finally
            {
                Object.DestroyImmediate(it);
            }
        }

        [Test]
        public void Sparks_come_with_speed_and_pressure_and_have_a_limit()
        {
            Assert.That(Scrape.SparksASecond(1.5f, 9f), Is.Zero);
            Assert.That(Scrape.SparksASecond(6f, 0f), Is.Zero);
            Assert.That(Scrape.SparksASecond(6f, 2f), Is.GreaterThan(Scrape.SparksASecond(4f, 2f)));
            Assert.That(Scrape.SparksASecond(40f, 90f), Is.EqualTo(Scrape.AtMost));
        }

        static Bounds Both(Bounds a, Bounds b)
        {
            a.Encapsulate(b);
            return a;
        }
    }
}
