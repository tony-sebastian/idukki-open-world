using Idukki.World;
using OpenWorld.World;
using UnityEngine;

namespace Idukki.Audio
{
    /// <summary>What is round the listener: leaf litter on the ground means trees, a shop means people. Asked at nine places, now and then.</summary>
    static class WhatIsRound
    {
        const int Places = 9;
        const float VillageWithin = 160f;

        public static void Look(Vector3 at, WildlifeSchedule tell)
        {
            float litter = 0f;
            int known = 0;
            int wet = 0;
            for (int k = 0; k < Places; k++)
            {
                Vector3 p = k == 0 ? at : at + Quaternion.Euler(0f, k * 45f, 0f) * Vector3.forward * (k % 2 == 0 ? 90f : 45f);
                if (WaterMap.Find(p, out float _))
                {
                    wet++;
                }

                if (!Litter(p, out float here))
                {
                    continue;
                }

                litter += here;
                known++;
            }

            tell.Forest = known > 0 ? Mathf.Clamp01(litter / known * 1.4f) : 0.5f;
            tell.Village = Mathf.Clamp01(Shops(at) * 0.25f + (1f - tell.Forest) * 0.35f);
            tell.Water = Mathf.Clamp01(wet / 3f);
        }

        // How much of the ground there is leaves: the first layer of the terrain's paint.
        static bool Litter(Vector3 at, out float share)
        {
            share = 0f;
            foreach (Terrain t in Ground.There())
            {
                TerrainData d = t.terrainData;
                Vector3 local = at - t.transform.position;
                bool on = local.x >= 0f && local.z >= 0f && local.x < d.size.x && local.z < d.size.z;
                if (!on || d.alphamapLayers < 1 || t.name != "Terrain")
                {
                    continue;
                }

                share = d.GetAlphamaps((int)(local.x / d.size.x * d.alphamapWidth), (int)(local.z / d.size.z * d.alphamapHeight), 1, 1)[
                    0,
                    0,
                    0
                ];
                return true;
            }

            return false;
        }

        static int Shops(Vector3 at)
        {
            int near = 0;
            foreach (Shop s in Shop.All)
            {
                if ((s.transform.position - at).sqrMagnitude < VillageWithin * VillageWithin)
                {
                    near++;
                }
            }

            return near;
        }
    }
}
