using System.Collections;
using System.Linq;
using Idukki.Player;
using Idukki.UI;
using Idukki.Vehicles;
using Idukki.World;
using UnityEngine;
using UnityEngine.UIElements;

namespace Idukki.DevTools
{
    /// <summary>
    /// TEMPORARY, for checking the world: a panel on the large map that sets the player down at any spot he has marked, at an important place, or at the hidden plantation; with his
    /// vehicle, if he is driving. To remove it: this file, its line in ScenePopulator.CreateScreens, MapNames.Kind.Hidden, the .check rules in WorldMap.uss and its play test.
    /// </summary>
    public sealed class CheckTeleport : MonoBehaviour
    {
        const float High = 1500f, Free = 0.35f; Button _go; VisualElement _panel;

        /// <summary>Whether he is on his way: the square he goes to may have to be loaded first.</summary>
        public bool Going { get; private set; }

        void Start()
        {
            WorldMap map = WorldMap.Instance; VisualElement root = map ? map.Root?.Q("map") : null; if (root == null) return;
            _panel = new VisualElement(); _panel.AddToClassList("check"); Label Text(string text, string css) { var l = new Label(text); l.AddToClassList(css); _panel.Add(l); return l; }
            Text("Go there (for checking)", "check__title"); Text("Click any spot on the map, then the button. Or choose a place.", "check__note");
            _go = new Button(() => { if (WorldMap.Goal is { } goal) Go(goal); }) { text = "Go to the marked spot" }; _go.AddToClassList("check__go"); _panel.Add(_go);
            var skies = new VisualElement(); skies.AddToClassList("check__skies"); _panel.Add(skies); foreach (Weather.Kind kind in System.Enum.GetValues(typeof(Weather.Kind))) { Weather.Kind k = kind; var b = new Button(() => { if (Weather.Instance) Weather.Instance.Set(k, true, true); }) { text = k.ToString() }; b.AddToClassList("check__sky"); skies.Add(b); }
            var free = new Button(() => { if (Weather.Instance) Weather.Instance.Release(); }) { text = "Changing" }; free.AddToClassList("check__sky"); skies.Add(free);
            var list = new ScrollView(ScrollViewMode.Vertical); list.AddToClassList("check__list"); _panel.Add(list); var names = FindAnyObjectByType<MapNames>();
            void Row(string name, Vector3 at) { if (WorldStreamer.Instance && !WorldStreamer.Instance.Exists(at)) return; var b = new Button(() => Go(at)) { text = name }; b.AddToClassList("check__row"); list.Add(b); }
            if (names) foreach (MapNames.Entry e in names.Entries.Where(e => e.What is MapNames.Kind.Hidden or MapNames.Kind.Important).OrderBy(e => e.What == MapNames.Kind.Hidden ? 0 : 1)) Row(e.Name, new Vector3(e.At.x, 0f, e.At.y));
            foreach (House h in House.All) { House at = h; Row(at.Name, at.Outside.position); }
            root.Add(_panel);
        }

        void Update() { if (_go != null && WorldMap.Instance.Open) _go.SetEnabled(WorldMap.Goal != null); }

        /// <summary>Sets him down there. The height is found once the ground is loaded.</summary>
        public void Go(Vector3 at) { if (!Going) StartCoroutine(Travel(at)); }

        IEnumerator Travel(Vector3 at)
        {
            PlayerSession player = PlayerSession.Instance; WorldStreamer world = WorldStreamer.Instance; if (!player || !world || !world.Exists(at)) yield break;
            Diagnostics.GameLog.Say("teleport", "to " + at.ToString("0") + " | " + Diagnostics.Pulse.Player());
            Going = true; WorldMap.Instance.Clear(); WorldMap.Instance.Show(false); VehicleController with = player.Current == PlayerSession.Mode.Driving ? player.Vehicle : null; float heading = player.transform.eulerAngles.y;
            player.StandAt(new Vector3(at.x, High, at.z), heading); yield return null; while (!world.IsLoaded(at)) { if (!player) yield break; yield return null; }
            Physics.SyncTransforms(); Vector3 feet = Ground(at, with ? 2.2f : Free); player.StandAt(feet, heading);
            if (with) { with.Teleport(feet + Vector3.up * 1.0f, Quaternion.Euler(0f, heading, 0f)); player.GetInto(with); }
            Going = false; Diagnostics.GameLog.Say("teleport", "set down at " + feet.ToString("0.0"));
        }

        // The ground there: not a roof and not the inside of a house, but the nearest free spot; on the water, if there is water.
        static Vector3 Ground(Vector3 at, float room)
        {
            for (float r = 0f; r < 40f; r += 2f) for (int k = 0, n = r < 1f ? 1 : 10; k < n; k++)
            {
                float a = k * Mathf.PI * 2f / n; var p = new Vector3(at.x + Mathf.Cos(a) * r, High * 2f, at.z + Mathf.Sin(a) * r); RaycastHit[] all = Physics.RaycastAll(p, Vector3.down, High * 4f, ~0, QueryTriggerInteraction.Ignore).Where(h => !h.collider.GetComponentInParent<PlayerWalker>()).OrderBy(h => h.distance).ToArray(); if (all.Length == 0) continue; RaycastHit hit = all[0];
                if (hit.collider is TerrainCollider && hit.collider.TryGetComponent(out Terrain t) && hit.point.y > t.SampleHeight(hit.point) + t.transform.position.y + 0.5f) continue;          // the top of a tree trunk
                if (hit.normal.y < 0.6f || hit.collider.GetComponentInParent<Rigidbody>() || Under(hit.collider.transform, "Buildings") || Under(hit.collider.transform, "Homes")) continue;
                Vector3 feet = hit.point + Vector3.up * 0.03f; if (WaterMap.Find(feet, out float level) && level > feet.y) return new Vector3(feet.x, level, feet.z);
                if (!Physics.CheckCapsule(feet + Vector3.up * (room + 0.35f), feet + Vector3.up * (room + 1.4f), room, ~0, QueryTriggerInteraction.Ignore) || r > 30f) return feet;
            }
            return new Vector3(at.x, Terrain.activeTerrains.Select(t => (t, d: at - t.transform.position)).Where(x => x.d.x >= 0f && x.d.z >= 0f && x.d.x <= x.t.terrainData.size.x && x.d.z <= x.t.terrainData.size.z).Select(x => x.t.SampleHeight(at) + x.t.transform.position.y).DefaultIfEmpty(1f).First() + 0.1f, at.z);
        }

        static bool Under(Transform t, string name) { for (; t; t = t.parent) if (t.name == name) return true; return false; }
    }
}
