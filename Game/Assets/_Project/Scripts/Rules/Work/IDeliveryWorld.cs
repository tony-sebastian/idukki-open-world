namespace Idukki.Rules.Work
{
    /// <summary>What carrying a load needs done in the world. The rule decides; this does.</summary>
    public interface IDeliveryWorld
    {
        /// <summary>Asks the trader where the load is to go. False if there is nowhere it can be taken.</summary>
        bool FindDestination(out float metresByRoad, out bool byAuto);

        /// <summary>One more sack is thrown on.</summary>
        void ASackGoesOn();

        /// <summary>The load stands on the vehicle now.</summary>
        void PutOn();

        /// <summary>The load is off the vehicle, and the way no longer shown.</summary>
        void TakeOff();

        /// <summary>Puts so many rupees in the driver's purse.</summary>
        void Pay(int rupees);

        /// <summary>Shows the way to where the load goes.</summary>
        void ShowTheWay();

        /// <summary>Tells the driver what has happened; the rupees are the pay offered or earned, where that is the news.</summary>
        void Tell(DeliveryNews news, int rupees);
    }
}
