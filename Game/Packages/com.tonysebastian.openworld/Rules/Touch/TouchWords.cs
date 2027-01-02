using System.Collections.Generic;

namespace OpenWorld.Rules.Touch
{
    /// <summary>What stands on a button: a sign and a word. The sign is a picture of that name (UI/Touch/Signs).</summary>
    public readonly struct TouchWord
    {
        public readonly string Sign;
        public readonly string Word;

        public TouchWord(string sign, string word)
        {
            Sign = sign;
            Word = word;
        }
    }

    /// <summary>What he could do here, as far as the words on the buttons go.</summary>
    public readonly struct TouchOffers
    {
        /// <summary>A vehicle on its side is to be set upright; he stands at a counter; what his house or a fare offers, in words.</summary>
        public readonly bool Upright;
        public readonly bool Counter;
        public readonly string Home;
        public readonly string Fare;

        public TouchOffers(bool upright, bool counter, string home, string fare)
        {
            Upright = upright;
            Counter = counter;
            Home = home ?? "";
            Fare = fare ?? "";
        }
    }

    /// <summary>
    /// The words and signs on a phone's buttons. Never the name of a key: there are none (the owner, 2027-01-01: "press F to enter ... should not
    /// be shown in Android").
    /// </summary>
    public static class TouchWords
    {
        static readonly Dictionary<TouchControl, TouchWord> s_always = new Dictionary<TouchControl, TouchWord>
        {
            { TouchControl.Stick, new TouchWord("", "Move") },
            { TouchControl.Sprint, new TouchWord("sprint", "Run") },
            { TouchControl.Mundu, new TouchWord("mundu", "Mundu") },
            { TouchControl.Weapon, new TouchWord("urumi", "Urumi") },
            { TouchControl.Strike, new TouchWord("fist", "Hit") },
            { TouchControl.Gas, new TouchWord("up", "Go") },
            { TouchControl.Brake, new TouchWord("stop", "Brake") },
            { TouchControl.Handbrake, new TouchWord("hold", "Park") },
            { TouchControl.SteerLeft, new TouchWord("left", "") },
            { TouchControl.SteerRight, new TouchWord("right", "") },
            { TouchControl.Wheel, new TouchWord("wheel", "") },
            { TouchControl.Horn, new TouchWord("horn", "Horn") },
            { TouchControl.Lamps, new TouchWord("lamps", "Lights") },
            { TouchControl.Recover, new TouchWord("upright", "Set upright") },
            { TouchControl.View, new TouchWord("view", "") },
            { TouchControl.Menu, new TouchWord("menu", "") },
            { TouchControl.Map, new TouchWord("", "Tap for map") },
        };

        public static TouchWord On(TouchControl control, TouchSight sight, TouchOffers offers)
        {
            switch (control)
            {
                case TouchControl.Jump:
                    return sight.Swimming ? new TouchWord("up", "Up") : new TouchWord("jump", "Jump");
                case TouchControl.Dive:
                    return sight.Swimming ? new TouchWord("down", "Under") : new TouchWord("roll", "Roll"); // into deep water any jump is a dive
                case TouchControl.Strike when sight.Armed:
                    return new TouchWord("urumi", "Strike");
                case TouchControl.Weapon when sight.Armed:
                    return new TouchWord("fist", "Put away");
                case TouchControl.Enter when sight.Driving:
                    return new TouchWord("out", "Get out");
                case TouchControl.Enter:
                    return offers.Upright ? new TouchWord("upright", "Set upright") : new TouchWord("car", "Get in");
                case TouchControl.Talk when offers.Counter:
                    return new TouchWord("shop", "Buy");
                case TouchControl.Talk:
                    return offers.Home.Length > 0 ? new TouchWord("home", offers.Home) : new TouchWord("chat", "Talk");
                case TouchControl.Work:
                    return new TouchWord("fare", offers.Fare);
                default:
                    return s_always[control];
            }
        }
    }
}
