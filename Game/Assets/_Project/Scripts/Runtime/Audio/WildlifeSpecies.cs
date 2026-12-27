namespace Idukki.Audio
{
    /// <summary>A bird of the Idukki hills that can be heard: how loud it is, how far it carries, how often it is chosen, where it calls from.</summary>
    public sealed class WildlifeSpecies
    {
        public readonly string Key, Name; public readonly float Loudness, ReachMetres, Commonness; public readonly bool Soars;

        WildlifeSpecies(string key, string name, float loudness, float reach, float commonness, bool soars = false) { Key = key; Name = name; Loudness = loudness; ReachMetres = reach; Commonness = commonness; Soars = soars; }

        /// <summary>
        /// Key is the middle of the recording's file name (SFX_Bird_[Key]_[n]). Pleasant voices are common; insistent ones (the
        /// hawk-cuckoo, the lapwing, the coppersmith's hammering) and loud ones are rare and usually far away.
        /// </summary>
        public static readonly WildlifeSpecies[] All =
        {
            new WildlifeSpecies("whistling_thrush", "Malabar whistling thrush", 0.70f, 220f, 1.8f),
            new WildlifeSpecies("magpie_robin", "Oriental magpie-robin", 0.60f, 150f, 1.8f),
            new WildlifeSpecies("bulbul_whiskered", "Red-whiskered bulbul", 0.55f, 130f, 2.0f),
            new WildlifeSpecies("bulbul_vented", "Red-vented bulbul", 0.55f, 130f, 1.4f),
            new WildlifeSpecies("dove", "Spotted dove", 0.55f, 130f, 1.8f),
            new WildlifeSpecies("barbet_white_cheeked", "White-cheeked barbet", 0.55f, 240f, 1.5f),
            new WildlifeSpecies("iora", "Common iora", 0.50f, 120f, 1.4f),
            new WildlifeSpecies("treepie", "Rufous treepie", 0.55f, 160f, 1.2f),
            new WildlifeSpecies("hill_myna", "Southern hill myna", 0.55f, 170f, 1.0f),
            new WildlifeSpecies("scimitar_babbler", "Indian scimitar babbler", 0.60f, 170f, 1.0f),
            new WildlifeSpecies("racket_drongo", "Greater racket-tailed drongo", 0.55f, 170f, 1.0f),
            new WildlifeSpecies("koel", "Asian koel", 0.65f, 280f, 1.0f),
            new WildlifeSpecies("coucal", "Greater coucal", 0.65f, 240f, 1.2f),
            new WildlifeSpecies("cuckoo", "Indian cuckoo", 0.60f, 280f, 0.9f),
            new WildlifeSpecies("myna", "Common myna", 0.50f, 120f, 1.2f),
            new WildlifeSpecies("tailorbird", "Common tailorbird", 0.40f, 90f, 0.8f),
            new WildlifeSpecies("crow_house", "House crow", 0.55f, 220f, 1.0f),
            new WildlifeSpecies("crow_large", "Large-billed crow", 0.55f, 240f, 0.8f),
            new WildlifeSpecies("kingfisher", "White-throated kingfisher", 0.50f, 200f, 0.6f),
            new WildlifeSpecies("owlet", "Jungle owlet", 0.50f, 200f, 0.6f),
            new WildlifeSpecies("babbler", "Jungle babbler", 0.45f, 130f, 0.5f),
            new WildlifeSpecies("parakeet", "Rose-ringed parakeet", 0.45f, 180f, 0.6f, true),
            new WildlifeSpecies("kite", "Brahminy kite", 0.50f, 320f, 0.7f, true),
            new WildlifeSpecies("serpent_eagle", "Crested serpent eagle", 0.55f, 420f, 0.7f, true),
            new WildlifeSpecies("hornbill", "Malabar grey hornbill", 0.55f, 260f, 0.5f),
            new WildlifeSpecies("junglefowl", "Grey junglefowl", 0.55f, 280f, 0.4f),
            new WildlifeSpecies("peafowl", "Indian peafowl", 0.60f, 420f, 0.3f),
            new WildlifeSpecies("barbet_coppersmith", "Coppersmith barbet", 0.40f, 200f, 0.4f),
            new WildlifeSpecies("lapwing", "Red-wattled lapwing", 0.45f, 240f, 0.3f),
            new WildlifeSpecies("hawk_cuckoo", "Common hawk-cuckoo", 0.45f, 300f, 0.25f),
        };
    }
}
