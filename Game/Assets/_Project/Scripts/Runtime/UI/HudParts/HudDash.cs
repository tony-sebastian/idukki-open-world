using System.Globalization;
using OpenWorld.Core;
using OpenWorld.Rules.Display;
using OpenWorld.Vehicles;
using UnityEngine;
using UnityEngine.UIElements;

namespace Idukki.UI
{
    /// <summary>The vehicle's panel: speed, gear, revs, and what crashes have done to it once there is something to show.</summary>
    sealed class HudDash
    {
        const float RevsTooHigh = 300f; // beyond where a driver changes up

        readonly VisualElement _dash;
        readonly VisualElement _revsFill;
        readonly VisualElement _revs;
        readonly VisualElement _engine;
        readonly VisualElement _engineFill;
        readonly Label _speed;
        readonly Label _gear;
        readonly Label _engineText;
        VehicleController _of;
        VehicleDamage _damage;
        int _speedShown = -1;
        int _gearShown = int.MinValue;

        public HudDash(VisualElement root)
        {
            _dash = root.Q("dash");
            _revsFill = root.Q("revs-fill");
            _revs = _revsFill.parent;
            _engine = root.Q("engine");
            _engineFill = root.Q("engine-fill");
            _speed = root.Q<Label>("speed");
            _gear = root.Q<Label>("gear");
            _engineText = root.Q<Label>("engine-text");
        }

        /// <param name="vehicle">Null when he is on foot.</param>
        public void Step(VehicleController vehicle)
        {
            _dash.There(vehicle);
            if (!vehicle)
            {
                return;
            }

            if (_of != vehicle)
            {
                _of = vehicle;
                _damage = vehicle.GetComponent<VehicleDamage>();
            }

            Numbers(Mathf.RoundToInt(vehicle.SpeedKmh), vehicle.Gear);
            _revsFill.Fill(Mathf.InverseLerp(0f, vehicle.Spec.GovernedRpm, vehicle.EngineRpm));
            _revs.EnableInClassList("revs--high", vehicle.EngineRpm > vehicle.Spec.ShiftUpRpm + RevsTooHigh);
            Report();
        }

        void Numbers(int speed, int gear)
        {
            if (speed != _speedShown)
            {
                _speed.text = speed.ToString(CultureInfo.InvariantCulture);
            }

            if (gear != _gearShown)
            {
                _gear.text = gear < 0 ? "R" : gear.ToString(CultureInfo.InvariantCulture);
            }

            _speedShown = speed;
            _gearShown = gear;
        }

        void Report()
        {
            bool counts = _damage && GameSettings.VehicleDamage;
            EngineReport report = counts
                ? EngineReport.Of(_damage.Health, _damage.OnFire, _damage.Wrecked)
                : EngineReport.Of(VehicleDamage.Full, false, false);
            _engine.There(report.Look != EngineLook.Whole);
            if (report.Look == EngineLook.Whole)
            {
                return;
            }

            _engineFill.Fill(_damage.Health / VehicleDamage.Full);
            _engine.EnableInClassList("engine--bad", report.Look == EngineLook.Bad);
            _engine.EnableInClassList("engine--worn", report.Look == EngineLook.Worn);
            _engineText.Write(report.Words);
        }
    }
}
