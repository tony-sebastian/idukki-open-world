namespace Idukki.Rules.Work
{
    /// <summary>What a ride needs done in the world: the people, the map and the purse. The rule decides; this does.</summary>
    public interface IRideWorld
    {
        /// <summary>Looks for somebody by the road who wants a ride and remembers him. False if nobody does.</summary>
        bool FindPassenger();

        /// <summary>Asks the remembered passenger where he wants to go. False if there is nowhere he can be taken.</summary>
        bool FindDestination(out float metresByRoad, out bool byJeep);

        /// <summary>Has him walk to the door.</summary>
        void CallToTheDoor();

        /// <summary>Has him stop where he is and wait again: the vehicle drove on before he was in.</summary>
        void WaitWhereHeIs();

        /// <summary>Forgets him: he is gone, or no longer wants a ride.</summary>
        void Forget();

        /// <summary>Lets him go back to what he was doing, and forgets him.</summary>
        void LetGo();

        /// <summary>Seats him in the vehicle.</summary>
        void Seat();

        /// <summary>Has him get down and walk off, and forgets him.</summary>
        void SetDown();

        /// <summary>Puts so many rupees in the driver's purse.</summary>
        void Pay(int rupees);

        /// <summary>Shows the way on the map: to the passenger, to the place he wants to go, or nothing.</summary>
        void ShowTheWay(RideStage to);

        /// <summary>Tells the driver what has happened; the rupees are the fare or what was earned, where that is the news.</summary>
        void Tell(RideNews news, int rupees, int bumps);
    }
}
