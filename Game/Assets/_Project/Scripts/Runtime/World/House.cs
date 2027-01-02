using System.Collections.Generic;
using Idukki.Core;
using Idukki.Rules.Saves;
using OpenWorld.World;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Idukki.World
{
    /// <summary>
    /// A house that can be lived in: he opens and shuts its door, its bed is where the player sleeps and saves, and a vehicle
    /// stands in the yard. The first is his; others are for sale. Points are children of the house, so a house can stand anywhere.
    /// </summary>
    public sealed partial class House : MonoBehaviour
    {
        const float OpenAngle = 98f;
        const float DegreesPerSecond = 130f;

        [AutoStaticsCleanup]
        public static readonly List<House> All = new List<House>();

        [SerializeField]
        string _name = "Home";

        [SerializeField]
        int _price; // 0: his from the beginning

        [SerializeField]
        Transform _door;

        [SerializeField]
        Transform _inside;

        [SerializeField]
        Transform _outside;

        [SerializeField]
        Transform _bed;

        [SerializeField]
        Transform _parking;

        float _angle;
        bool _open;
        Quaternion _shut;
        LeafBeforeHim _leaf;

        public string Name => _name;
        public int Price => _price;
        public bool Owned => _price == 0 || SaveGame.Current.Houses.Contains(_name);

        /// <summary>Just inside the front door, facing out; where he ends up when he comes out; beside the bed; where a vehicle stands.</summary>
        public Transform Inside => _inside;
        public Transform Outside => _outside;
        public Transform Bed => _bed;
        public Transform Parking => _parking;

        /// <summary>0 shut, 1 wide open.</summary>
        public float DoorOpen => _angle / OpenAngle;

        /// <summary>The door itself, and whether it stands open or is being opened.</summary>
        public Vector3 Leaf => _door.position;
        public bool DoorIsOpen => _open;

        /// <summary>Opens the front door, or shuts it.</summary>
        public void TurnDoor() => _open = !_open;

        public void Configure(string name, int price, Transform door, Transform inside, Transform outside, Transform bed, Transform parking)
        {
            _name = name;
            _price = price;
            _door = door;
            _inside = inside;
            _outside = outside;
            _bed = bed;
            _parking = parking;
        }

        /// <summary>Pays for the house and saves. False if it is his already or he has not the money.</summary>
        public bool Buy()
        {
            SavedGame game = SaveGame.Current;
            if (Owned || game.Money < _price)
            {
                return false;
            }

            game.Money -= _price;
            game.Houses.Add(_name);
            SaveGame.Write();
            return true;
        }

        void Awake()
        {
            _shut = _door.localRotation;
            _leaf = new LeafBeforeHim(_door);
        }

        void OnEnable() => All.Add(this);

        void OnDisable() => All.Remove(this);

        void Update()
        {
            bool open = _open;
            float angle = Mathf.MoveTowards(_angle, open ? OpenAngle : 0f, DegreesPerSecond * Time.deltaTime);
            bool turns = !Mathf.Approximately(angle, _angle);
            _leaf.Step(turns);
            if (!turns)
            {
                return;
            }

            if (open == (_angle < angle) && (_angle <= 0f || _angle >= OpenAngle))
            {
                OpenWorld.Core.EffectSounds.Play("Door", _door.position, 0.7f, 2.5f);
            }

            _angle = angle;
            _door.localRotation = _shut * Quaternion.Euler(0f, _angle, 0f);
        }
    }
}
