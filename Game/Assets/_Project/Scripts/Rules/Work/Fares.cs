using System;

namespace Idukki.Rules.Work
{
    /// <summary>
    /// What carrying people and goods pays, in whole rupees. Passengers pay Kerala's auto fare: a least amount for the first stretch,
    /// then so much a kilometre by the shortest road; a jeep costs more. A load pays by the distance, and by how much of it arrives whole.
    /// </summary>
    public static class Fares
    {
        const float LeastFare = 30f;
        const float LeastFareCovers = 1500f;
        const float PerKilometre = 15f;
        const float JeepTimes = 1.6f;
        const float TipForASmoothRide = 1.1f;
        const float LostForEachBump = 0.1f;
        const float NeverUnder = 0.5f;
        const float LoadBasePay = 90f;
        const float LoadPerKilometre = 26f;
        const float AutoShareOfALoad = 0.6f;

        /// <summary>The fare for a ride of so many metres by road.</summary>
        public static int ForARide(float metres, bool jeep)
        {
            float beyondTheFirstStretch = MathF.Max(0f, metres - LeastFareCovers);
            float fare = LeastFare + beyondTheFirstStretch * 0.001f * PerKilometre;
            return Rupees(fare * (jeep ? JeepTimes : 1f));
        }

        /// <summary>What is really handed over: a tip of a tenth for a smooth ride, a tenth less for every bump, never under half.</summary>
        public static int PaidForARide(int fare, int bumps)
        {
            if (bumps == 0)
            {
                return Rupees(fare * TipForASmoothRide);
            }

            float share = MathF.Max(NeverUnder, 1f - LostForEachBump * bumps);
            return Rupees(fare * share);
        }

        /// <summary>What a trader offers for taking a load so many metres by road. An auto carries less and is paid less.</summary>
        public static int ForALoad(float metres, bool auto)
        {
            float pay = LoadBasePay + metres * 0.001f * LoadPerKilometre;
            return Rupees(pay * (auto ? AutoShareOfALoad : 1f));
        }

        /// <summary>What is paid when the load arrives: the offer, by the share of it that is still whole.</summary>
        public static int PaidForALoad(int pay, float whole)
        {
            return Rupees(pay * whole);
        }

        static int Rupees(float amount)
        {
            return (int)MathF.Round(amount);
        }
    }
}
