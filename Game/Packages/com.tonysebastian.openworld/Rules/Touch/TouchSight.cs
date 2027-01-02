namespace OpenWorld.Rules.Touch
{
    /// <summary>How he steers on a phone.</summary>
    public enum Steering
    {
        /// <summary>Two arrows under the left thumb.</summary>
        Arrows = 0,

        /// <summary>A wheel that is turned.</summary>
        Wheel = 1,

        /// <summary>The phone itself is tilted.</summary>
        Tilt = 2,
    }

    /// <summary>What is going on, as far as it decides which buttons he can use.</summary>
    public readonly struct TouchSight
    {
        public readonly bool Driving;
        public readonly bool VehicleNear;
        public readonly bool SomebodyToTalkTo;
        public readonly bool Swimming;
        public readonly bool Armed;
        public readonly bool Fighting;
        public readonly bool CanGetOut;
        public readonly bool WorkOffered;
        public readonly bool OnItsSide;
        public readonly bool MenuOpen;
        public readonly Steering Steering;

        public TouchSight(
            bool driving,
            bool vehicleNear,
            bool somebodyToTalkTo,
            bool swimming,
            bool armed,
            bool fighting,
            bool canGetOut,
            bool workOffered,
            bool onItsSide,
            bool menuOpen,
            Steering steering
        )
        {
            Driving = driving;
            VehicleNear = vehicleNear;
            SomebodyToTalkTo = somebodyToTalkTo;
            Swimming = swimming;
            Armed = armed;
            Fighting = fighting;
            CanGetOut = canGetOut;
            WorkOffered = workOffered;
            OnItsSide = onItsSide;
            MenuOpen = menuOpen;
            Steering = steering;
        }

        /// <summary>
        /// Whether a button is on the screen now. A button is there when pressing it would do something, and no longer: a screen full of
        /// buttons is a gamepad drawn on glass (docs/briefs/four-platforms.md).
        /// </summary>
        public bool Shows(TouchControl control)
        {
            if (MenuOpen)
            {
                return false;
            }

            switch (control)
            {
                case TouchControl.View:
                case TouchControl.Map:
                case TouchControl.Menu:
                    return true;
                case TouchControl.Stick:
                case TouchControl.Sprint:
                case TouchControl.Dive:
                    return !Driving;
                case TouchControl.Jump:
                    return !Driving;
                case TouchControl.Strike:
                    return !Driving && !Swimming;
                case TouchControl.Weapon:
                    return !Driving && !Swimming;
                case TouchControl.Mundu:
                    return !Driving && !Swimming && !Fighting && !Armed;
                case TouchControl.Talk:
                    return !Driving && SomebodyToTalkTo;
                case TouchControl.Enter:
                    return Driving ? CanGetOut : VehicleNear;
                case TouchControl.Gas:
                case TouchControl.Brake:
                case TouchControl.Handbrake:
                case TouchControl.Horn:
                case TouchControl.Lamps:
                    return Driving;
                case TouchControl.SteerLeft:
                case TouchControl.SteerRight:
                    return Driving && Steering == Steering.Arrows;
                case TouchControl.Wheel:
                    return Driving && Steering == Steering.Wheel;
                case TouchControl.Work:
                    return Driving && WorkOffered;
                case TouchControl.Recover:
                    return Driving && OnItsSide;
                default:
                    return false;
            }
        }
    }
}
