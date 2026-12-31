using Idukki.Rules.Water;
using UnityEngine;

namespace Idukki.Animals
{
    /// <summary>Where a crocodile lives and where it goes now: the place in the world for what its mind wants (Rules/Water/CrocodileMind).</summary>
    sealed class CrocodileWay
    {
        readonly Transform _it;

        public CrocodileWay(Transform it, Vector3 home)
        {
            _it = it;
            Home = home;
            Goal = home;
        }

        public Vector3 Home { get; private set; }

        public Vector3 Goal { get; private set; }

        /// <summary>It goes no further, and back to where it lives.</summary>
        public void Turns() => Goal = Home;

        public void Choose(CrocodileMind mind, Vector3 him)
        {
            switch (mind.Goal)
            {
                case CrocodileGoal.Him:
                    Goal = him;
                    break;
                case CrocodileGoal.Anywhere:
                    Goal = CrocodileSurroundings.Somewhere(Home, mind.Wanders);
                    break;
                case CrocodileGoal.AwayFromHim:
                    Goal = CrocodileSurroundings.AwayFrom(him, _it, Home);
                    break;
                case CrocodileGoal.ABank:
                    bool lies = CrocodileSurroundings.Bank(_it.position, out Vector3 bank);
                    if (lies)
                    {
                        Goal = bank;
                    }

                    mind.FoundABank(lies);
                    break;
                case CrocodileGoal.DeepWater:
                    bool deep = CrocodileSurroundings.NearestWater(_it.position, out Vector3 there);
                    if (deep)
                    {
                        Home = there;
                    }

                    Goal = Home;
                    mind.FoundWater(deep);
                    break;
            }
        }
    }
}
