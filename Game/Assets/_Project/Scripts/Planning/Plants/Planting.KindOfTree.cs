using UnityEngine;

namespace Idukki.Planning
{
    public static partial class Planting
    {
        /// <summary>
        /// Which tree stands at a point: only kinds that grow in Idukki, and each where it does. Round the houses coconut (not in the cold), arecanut,
        /// jackfruit, mango, banana, cocoa and murikku with pepper;
        /// along roads the trees planted for their flowers; on the cardamom hills karuna, red cedar, jackfruit, silver oak with pepper, anjili and fishtail
        /// palm; bamboo by the water; eucalyptus in blocks high up;
        /// rubber and teak in blocks low down.
        /// </summary>
        static string Kind(WorldWindow build, PlantList planter, Vector2 p, float house, byte cover, float height) =>
            new KindOfTree(build, planter, p, house, cover, height).Run();

        sealed class KindOfTree
        {
            readonly WorldWindow _build;
            readonly PlantList _planter;
            readonly Vector2 _p;
            readonly float _house;
            readonly byte _cover;
            readonly float _height;
            float _pick;

            public KindOfTree(WorldWindow build, PlantList planter, Vector2 p, float house, byte cover, float height)
            {
                _build = build;
                _planter = planter;
                _p = p;
                _house = house;
                _cover = cover;
                _height = height;
            }

            public string Run()
            {
                return Choose();
            }

            string Choose()
            {
                _pick = _planter.Chance();
                float special = _planter.Chance();
                float road = _build.RoadNear.Distance(_p);
                float x = _p.x + _build.Shift.x + 700f;
                float z = _p.y + _build.Shift.y + 700f;
                float block = Noise.Mixed(x, z, 210f, 17f);
                bool high = _height > 850f;
                if ((_house < 45f || road < 20f) && special > 0.90f)
                {
                    return high
                        ? One((0.45f, "Tree_Jacaranda_A"), (0.25f, "Tree_Gulmohar_A"), (0.15f, "Tree_Konna_A"), (0.15f, "Tree_TulipTree_A"))
                        : One((0.60f, "Tree_Gulmohar_A"), (0.25f, "Tree_Konna_A"), (0.15f, "Tree_TulipTree_A"));
                }

                if (_house < 45f && special < 0.80f)
                {
                    return One(
                        (_height < 950f ? 0.16f : 0.05f, "Tree_Coconut_A"),
                        (_height < 950f ? 0.08f : 0f, "Tree_Coconut_B"), // one in three carries pepper
                        (0.10f, "Tree_Arecanut_A"),
                        (0.06f, "Tree_Arecanut_B"),
                        (0.15f, "Tree_Jackfruit_A"),
                        (0.10f, "Tree_Mango_A"),
                        (0.15f, "Plant_Banana_A"),
                        (_height < 800f ? 0.08f : 0.01f, "Shrub_Cocoa_A"),
                        (0.12f, "Tree_Murikku_A")
                    );
                }

                if (_build.WaterNear.Distance(_p) < 26f && special < 0.45f)
                {
                    return "Tree_Bamboo_A";
                }

                if (_cover == LandCoverClass.Trees && block > 0.66f)
                {
                    if (_height > 900f)
                    {
                        return "Tree_Eucalyptus_A";
                    }

                    if (_height < 520f)
                    {
                        return "Tree_Rubber_A";
                    }
                }
                if (_cover == LandCoverClass.Trees && block < 0.27f && _height < 620f)
                {
                    return "Tree_Teak_A";
                }

                return AnyTree();
            }

            string AnyTree()
            {
                return One(
                    (0.22f, "Tree_Karuna_A"),
                    (0.17f, "Tree_RedCedar_A"),
                    (0.15f, "Tree_Jackfruit_A"),
                    (0.10f, "Tree_SilverOak_A"),
                    (0.14f, "Tree_Anjili_A"),
                    (0.08f, "Tree_Murikku_A"),
                    (0.05f, "Tree_Mango_A"),
                    (0.04f, "Tree_Fishtail_A"),
                    (0.02f, "Tree_TulipTree_A")
                );
            }

            string One(params (float share, string kind)[] of)
            {
                float sum = 0f;
                foreach (var o in of)
                {
                    sum += o.share;
                }

                float at = _pick * sum;
                foreach (var o in of)
                {
                    at -= o.share;
                    if (at <= 0f)
                    {
                        return o.kind;
                    }
                }
                return of[^1].kind;
            }
        }
    }
}
