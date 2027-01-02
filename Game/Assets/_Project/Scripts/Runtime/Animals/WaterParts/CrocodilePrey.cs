using System.Linq;
using Idukki.Player;
using Idukki.Rules.Water;
using OpenWorld.Player;
using OpenWorld.Rules.People;
using OpenWorld.Vehicles;
using OpenWorld.World;
using UnityEngine;

namespace Idukki.Animals
{
    /// <summary>What a crocodile sees of the player, whom alone it goes for, and what it hears.</summary>
    sealed class CrocodilePrey
    {
        const float Snout = 1.27f;
        const float NoOne = 999f;
        const float DeepEnough = 0.7f;
        const float OneWater = 0.5f;
        const float HearsAnEngineWithin = 13f;

        readonly Transform _it;
        PlayerWalker _man;
        PlayerHealth _health;
        Vector3 _at;
        bool _there;

        public CrocodilePrey(Transform it) => _it = it;

        /// <summary>Where the man is, whether it can go for him or not.</summary>
        public Vector3 Look()
        {
            PlayerSession session = PlayerSession.Instance;
            _there = false;
            if (!session)
            {
                return _at;
            }

            if (!_man)
            {
                _man = session.GetComponent<PlayerWalker>();
                _health = session.GetComponent<PlayerHealth>();
            }

            _at = session.transform.position;
            _there = session.Current == PlayerSession.Mode.OnFoot && !_health.IsDown;
            return _at;
        }

        public CrocodileSight Seen(Water water, bool swims, Vector3 goal)
        {
            Vector3 at = _it.position;
            return new CrocodileSight
            {
                Away = _there ? CrocodileSurroundings.Flat(at, _at) : NoOne,
                FromTheSnout = _there ? CrocodileSurroundings.Flat(at + _it.forward * Snout, _at) : NoOne,
                Prey = _there && swims && InTheSame(water),
                Swimming = swims,
                ToTheGoal = CrocodileSurroundings.Flat(at, goal),
                Noise = VehicleController.All.Any(v =>
                    v && v.Occupied && CrocodileSurroundings.Flat(v.transform.position, at) < HearsAnEngineWithin
                ),
            };
        }

        public void Bitten(float harm) => _health.Strike(_it.position, BodyPart.Leg, harm);

        bool InTheSame(Water water)
        {
            return _man.WaterDepth > DeepEnough && WaterMap.Find(_at, out Water his) && Mathf.Abs(his.Surface - water.Surface) < OneWater;
        }
    }
}
