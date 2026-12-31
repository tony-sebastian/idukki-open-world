using System;
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;

namespace Idukki.Core
{
    /// <summary>
    /// What people say, in Malayalam letters. Everywhere else in the code a line is written in Latin letters, so that it can be read and searched in any
    /// editor; this is the one table that turns
    /// it into the script the subtitle shows. A line that is missing here is shown as written. Every line is the owner's to correct.
    /// </summary>
    public static class Malayalam
    {
        [NoAutoStaticsCleanup]
        static readonly Dictionary<string, string> Lines = new Dictionary<string, string>
        {
            // Auto drivers
            { "Evidekka, chetta?", "എവിടേക്കാ, ചേട്ടാ?" },
            { "Auto veno?", "ഓട്ടോ വേണോ?" },
            { "Keri irikku, vegam pokam.", "കേറി ഇരിക്ക്, വേഗം പോകാം." },
            { "Meter itte pokoo.", "മീറ്റർ ഇട്ടേ പോകൂ." },
            // Shopkeepers
            { "Entha vende?", "എന്താ വേണ്ടേ?" },
            { "Chaya kudikkunno?", "ചായ കുടിക്കുന്നോ?" },
            { "Nalla choodu parippuvada undu.", "നല്ല ചൂട് പരിപ്പുവട ഉണ്ട്." },
            { "Pinne kanam.", "പിന്നെ കാണാം." },
            { "Ithaa, nalla choodu chaya.", "ഇതാ, നല്ല ചൂട് ചായ." },
            { "Ippo chuttathe ullu.", "ഇപ്പോ ചുട്ടതേ ഉള്ളൂ." },
            { "Kazhinju. Kannadi nokku.", "കഴിഞ്ഞു. കണ്ണാടി നോക്ക്." },
            { "Choru iniyum veno?", "ചോറ് ഇനിയും വേണോ?" },
            { "Murivu nanayathe nokkanam.", "മുറിവ് നനയാതെ നോക്കണം." },
            { "Nadan pazhama.", "നാടൻ പഴമാ." },
            { "Uppo madhuramo?", "ഉപ്പോ മധുരമോ?" },
            { "Choodode kazhikku.", "ചൂടോടെ കഴിക്ക്." },
            { "Ippo varuthatha.", "ഇപ്പോ വറുത്തതാ." },
            { "Ithu nannayi cherum.", "ഇത് നന്നായി ചേരും." },
            // Police
            { "Evide pokunnu?", "എവിടെ പോകുന്നു?" },
            { "License undo?", "ലൈസൻസ് ഉണ്ടോ?" },
            { "Pathukke poyal mathi.", "പതുക്കെ പോയാൽ മതി." },
            // Anybody
            { "Namaskaram.", "നമസ്കാരം." },
            { "Sukhamano?", "സുഖമാണോ?" },
            { "Mazha varunnundu.", "മഴ വരുന്നുണ്ട്." },
            { "Sookshichu ponam, valavu kooduthala.", "സൂക്ഷിച്ച് പോണം, വളവ് കൂടുതലാ." },
            // Passengers
            { "Valare nannayi, balance vecho.", "വളരെ നന്നായി, ബാലൻസ് വെച്ചോ." },
            { "Ithirikkoode sookshichu odikkanam.", "ഇത്തിരിക്കൂടെ സൂക്ഷിച്ച് ഓടിക്കണം." },
            { "Ente daivame! Ini njan nadannolam.", "എന്റെ ദൈവമേ! ഇനി ഞാൻ നടന്നോളാം." },
        };

        // Lines with a place in them: the place stands where {0} is.
        [NoAutoStaticsCleanup]
        static readonly (string latin, string script)[] WithPlace =
        {
            ("{0} vare pokanam.", "{0} വരെ പോകണം."),
            ("{0} pokumo, chetta?", "{0} പോകുമോ, ചേട്ടാ?"),
            ("{0}, pathukke poyal mathi.", "{0}, പതുക്കെ പോയാൽ മതി."),
        };

        [NoAutoStaticsCleanup]
        static readonly Dictionary<string, string> Places = new Dictionary<string, string>
        {
            { "Kunnimanikkavu", "കുന്നിമണിക്കാവ്" },
            { "Elathottam", "ഏലത്തോട്ടം" },
            { "Vadakkumala", "വടക്കുമല" },
            { "Kattumadam", "കാറ്റുമാടം" },
            { "Mazhavilchattam", "മഴവിൽച്ചാട്ടം" },
            { "Thenurava", "തേനുറവ" },
            { "Shankhuppuzha Bridge", "ശംഖുപ്പുഴ പാലം" },
            { "Vadakkumala Bridge", "വടക്കുമല പാലം" },
        };

        /// <summary>The line in Malayalam letters, or null when it is not in the table.</summary>
        public static string Of(string said)
        {
            if (string.IsNullOrEmpty(said))
            {
                return null;
            }

            if (Lines.TryGetValue(said, out string script))
            {
                return script;
            }

            foreach ((string latin, string with) in WithPlace)
            {
                string tail = latin.Substring(3);
                if (!said.EndsWith(tail, StringComparison.Ordinal))
                {
                    continue;
                }

                string place = said.Substring(0, said.Length - tail.Length);
                return with.Replace("{0}", Places.TryGetValue(place, out string known) ? known : place);
            }
            return null;
        }
    }
}
