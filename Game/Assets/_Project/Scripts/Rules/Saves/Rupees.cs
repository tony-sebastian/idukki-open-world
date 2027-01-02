using System;
using System.Globalization;

namespace Idukki.Rules.Saves
{
    /// <summary>Money as it is written in India.</summary>
    public static class Rupees
    {
        /// <summary>1,50,000: the last three figures together, the others two by two.</summary>
        public static string Written(int amount)
        {
            string digits = Math.Abs((long)amount).ToString(CultureInfo.InvariantCulture);
            string tail = digits.Length > 3 ? digits[^3..] : digits;
            string head = digits.Length > 3 ? digits[..^3] : "";
            while (head.Length > 2)
            {
                tail = head[^2..] + "," + tail;
                head = head[..^2];
            }

            return (amount < 0 ? "-" : "") + "\u20b9 " + (head.Length > 0 ? head + "," : "") + tail;
        }
    }
}
