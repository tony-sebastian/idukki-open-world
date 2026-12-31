using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Profiling;
using UnityEditorInternal;
using UnityEngine;

namespace Idukki.Editor.Build
{
    /// <summary>
    /// What throws memory away in every picture, and how much: with <see cref="PlayHere"/> and the start option -idukki-garbage. The game is let run until it
    /// has settled, nothing is drawn, and Unity's profiler is read for a hundred pictures. Lines begin with IDUKKI_GARBAGE.
    /// </summary>
    public static class GarbageList
    {
        const float SettlesIn = 45f;
        const int Pictures = 100;

        [InitializeOnLoadMethod]
        static void Boot()
        {
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-idukki-garbage") >= 0)
            {
                EditorApplication.update += Look;
            }
        }

        static void Look()
        {
            if (!EditorApplication.isPlaying || Time.realtimeSinceStartup < SettlesIn)
            {
                return;
            }

            if (!ProfilerDriver.enabled)
            {
                Camera.main.cullingMask = 0;
                ProfilerDriver.ClearAllFrames();
                ProfilerDriver.enabled = true;
                UnityEngine.Profiling.Profiler.enabled = true;
                return;
            }

            if (ProfilerDriver.lastFrameIndex - ProfilerDriver.firstFrameIndex < Pictures)
            {
                return;
            }

            EditorApplication.update -= Look;
            UnityEngine.Profiling.Profiler.enabled = false;
            Print();
        }

        static void Print()
        {
            var thrown = new Dictionary<string, float>();
            int last = ProfilerDriver.lastFrameIndex - 1;
            int first = last - Pictures + 2;
            for (int frame = first; frame <= last; frame++)
            {
                const HierarchyFrameDataView.ViewModes Merged = HierarchyFrameDataView.ViewModes.MergeSamplesWithTheSameName;
                using HierarchyFrameDataView view = ProfilerDriver.GetHierarchyFrameDataView(
                    frame,
                    0,
                    Merged,
                    HierarchyFrameDataView.columnGcMemory,
                    false
                );
                if (view.valid)
                {
                    Add(view, view.GetRootItemID(), thrown);
                }
            }

            float pictures = last - first + 1;
            Debug.Log($"IDUKKI_GARBAGE {thrown.Values.Sum() / pictures / 1024f:0.0} KB a picture, over {pictures} pictures");
            foreach (KeyValuePair<string, float> one in thrown.OrderByDescending(o => o.Value).Take(50))
            {
                Debug.Log($"IDUKKI_GARBAGE {one.Value / pictures:0} bytes: {one.Key}");
            }

            Debug.Log("IDUKKI_GARBAGE done");
        }

        // What an item throws away itself, without what its children do.
        static void Add(HierarchyFrameDataView view, int item, Dictionary<string, float> thrown)
        {
            var children = new List<int>();
            view.GetItemChildren(item, children);
            float own = view.GetItemColumnDataAsFloat(item, HierarchyFrameDataView.columnGcMemory);
            foreach (int child in children)
            {
                if (view.GetItemName(child) == "GC.Alloc")
                {
                    continue;
                }

                own -= view.GetItemColumnDataAsFloat(child, HierarchyFrameDataView.columnGcMemory);
                Add(view, child, thrown);
            }

            if (own < 1f)
            {
                return;
            }

            string name = view.GetItemName(item);
            thrown[name] = (thrown.TryGetValue(name, out float had) ? had : 0f) + own;
        }
    }
}
