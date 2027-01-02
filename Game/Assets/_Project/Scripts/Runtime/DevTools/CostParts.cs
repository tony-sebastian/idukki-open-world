using System;
using System.Collections.Generic;
using System.Linq;
using OpenWorld.Rendering;
using OpenWorld.World;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Idukki.DevTools
{
    /// <summary>The parts of a picture that <see cref="CostProbe"/> leaves out one by one: shadows, grass, trees, every kind of thing in view.</summary>
    static class CostParts
    {
        static readonly int HardLeaves = Shader.PropertyToID("_IdukkiHardLeaves");

        /// <summary>Everything that can be left out of this view: what is always there, and every kind of thing in sight.</summary>
        public static IEnumerable<(string What, Action<bool> There)> All() => Always().Concat(InSight());

        /// <summary>The parts that every view has.</summary>
        public static IEnumerable<(string What, Action<bool> There)> Always()
        {
            Camera eye = Camera.main;
            UniversalAdditionalCameraData how = eye.GetUniversalAdditionalCameraData();
            bool shadows = how.renderShadows;
            bool colours = how.renderPostProcessing;
            Terrain[] grounds = Ground.There().ToArray();
            FarForest[] forests = UnityEngine.Object.FindObjectsByType<FarForest>();
            QualityLevels levels = QualityLevels.Instance;
            yield return ("shadows", there => how.renderShadows = there && shadows);
            yield return ("colours, bloom", there => how.renderPostProcessing = there && colours);
            yield return ("grass", there => Without(levels, there, grounds, t => t.detailObjectDistance = 0f));
            yield return ("trees and shrubs", there =>
            {
                Without(levels, there, grounds, t => t.treeDistance = 0f);
                Each(forests, f => f.enabled = there);
            });
            yield return ("smooth leaf edges", there => Shader.SetGlobalFloat(HardLeaves, there ? 0f : 1f));
            yield return ("ground", there => Each(grounds, t => t.drawHeightmap = there));
            yield return ("water mirror", there => eye.GetComponent<WaterMirror>().enabled = there);
        }

        static IEnumerable<(string What, Action<bool> There)> InSight()
        {
            foreach (
                IGrouping<string, Renderer> kind in UnityEngine
                    .Object.FindObjectsByType<Renderer>()
                    .Where(r => r.enabled && r.isVisible)
                    .GroupBy(Kind)
            )
            {
                Renderer[] these = kind.ToArray();
                yield return ($"{kind.Key} ({these.Length})", there => Each(these, r => r.enabled = there));
            }
        }

        static void Each<T>(IEnumerable<T> all, Action<T> does)
            where T : UnityEngine.Object
        {
            foreach (T one in all.Where(o => o))
            {
                does(one);
            }
        }

        // The levels put back what they want on the ground as soon as they are at work again.
        static void Without(QualityLevels levels, bool there, Terrain[] grounds, Action<Terrain> leavesOut)
        {
            levels.enabled = there;
            if (!there)
            {
                Each(grounds, leavesOut);
            }
        }

        // What it belongs to: the name under the square of the world, or at the very top.
        static string Kind(Renderer r)
        {
            Transform t = r.transform;
            while (t.parent && t.parent.parent && !t.parent.name.StartsWith("Square", StringComparison.Ordinal))
            {
                t = t.parent;
            }

            string name = t.parent && t.parent.name.StartsWith("Square", StringComparison.Ordinal) ? t.name : t.root.name;
            return name.Split('(')[0].TrimEnd(' ', '0', '1', '2', '3', '4', '5', '6', '7', '8', '9');
        }
    }
}
