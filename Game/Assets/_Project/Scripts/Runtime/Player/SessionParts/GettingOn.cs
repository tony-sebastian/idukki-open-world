using Idukki.People;
using Idukki.Rules.Dress;
using OpenWorld.Vehicles;
using UnityEngine;

namespace Idukki.Player
{
    /// <summary>He gets on what he sits astride of with his mundu folded, and folds it first if it is let down. When, is the rule's (FoldsFirst).</summary>
    sealed class GettingOn
    {
        readonly FoldsFirst _rule = new FoldsFirst();
        VehicleController _onto;
        Mundu _mundu;

        bool Ready => !_mundu || _mundu.ReadyToRide;

        /// <summary>He wants to get in or on: what he gets into at once, or nothing if he folds his mundu first.</summary>
        public VehicleController Asks(VehicleController onto)
        {
            _onto = onto;
            PlayerBody body = _mundu ? null : Object.FindAnyObjectByType<PlayerBody>();
            _mundu = body ? body.GetComponent<Mundu>() : _mundu;
            bool astride = onto.TryGetComponent(out VehicleCabin cabin) && cabin.Astride;
            if (_rule.MayGetOn(astride, Ready))
            {
                return onto;
            }

            _mundu.FoldToRide();
            return null;
        }

        /// <summary>What he gets on in this moment, or nothing.</summary>
        /// <param name="beside">The vehicle within his reach.</param>
        public VehicleController Now(VehicleController beside) => _rule.Step(beside && beside == _onto, Ready) ? _onto : null;
    }
}
