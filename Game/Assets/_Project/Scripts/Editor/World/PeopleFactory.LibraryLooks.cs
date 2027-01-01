using System.Collections.Generic;
using Idukki.People;
using UnityEngine;

namespace Idukki.Editor.World
{
    public static partial class PeopleFactory
    {
        // ---- The men of the village on the library's body (decision 0008, backlog N9) ---------------------------------------------
        // Until 2026-12-30 every man but the drivers was a MakeHuman body with its own, poorer hands and clothes. Each is now the
        // player's body (Rocketbox, MIT), with his clothes made as cloth, and made his own man by what can be changed without a new
        // model: height, girth, skin, grey in the hair, what he has on and how he wears it. The face is the same on all of them
        // until the owner has chosen about faces (decision 0008, open point). The police stay as they were: no trousers exist yet.
        sealed class ManLook
        {
            public float Height { get; set; } = 1f;
            public float Girth { get; set; } = 1f;
            public float Grey { get; set; }
            public Color Skin { get; set; } = Color.white;
            public Color? Shirt { get; set; }
            public bool Folded { get; set; }
            public bool Shoes { get; set; } = true;
            public string Kaili { get; set; } // Kaili: the name of his cloth (Tools/blender/kaili.py); none: the white mundu with its kara
        }

        static readonly Dictionary<string, ManLook> LibraryMen = new Dictionary<string, ManLook>
        {
            ["Man_Mundu"] = new ManLook
            {
                Skin = Rgb(0.97f, 0.94f, 0.92f),
                Shirt = Rgb(0.90f, 0.90f, 0.87f),
                Kaili = "Brown_Stripe",
            },
            ["Man_Stout"] = new ManLook
            {
                Height = 0.98f,
                Girth = 1.22f,
                Grey = 0.35f,
                Skin = Rgb(0.90f, 0.85f, 0.82f),
                Shirt = Rgb(0.86f, 0.78f, 0.62f),
                Folded = true,
                Kaili = "Violet_Check",
            },
            ["Man_Thin"] = new ManLook
            {
                Height = 1.03f,
                Girth = 0.93f,
                Skin = Rgb(0.80f, 0.74f, 0.70f),
                Shirt = Rgb(0.20f, 0.42f, 0.52f),
                Kaili = "Green_Check",
            },
            ["Man_Lungi_Home"] = new ManLook
            {
                Height = 0.99f,
                Girth = 1.08f,
                Grey = 0.10f,
                Skin = Rgb(0.86f, 0.80f, 0.76f),
                Shoes = false,
                Kaili = "Blue_Check",
            },
            ["Man_Young"] = new ManLook
            {
                Height = 1.01f,
                Girth = 0.97f,
                Skin = Rgb(1.00f, 0.97f, 0.95f),
                Shirt = Rgb(0.93f, 0.62f, 0.16f),
                Folded = true,
                Kaili = "Maroon_Check",
            },
            ["Man_Old"] = new ManLook
            {
                Height = 0.96f,
                Girth = 0.95f,
                Grey = 0.85f,
                Skin = Rgb(0.90f, 0.84f, 0.80f),
                Shirt = Rgb(0.93f, 0.92f, 0.88f),
                Shoes = false,
                Kaili = "White_Blue_Lines",
            }, // in a shirt: the body under it is an athlete's, not an old man's
            ["Man_Drummer"] = new ManLook
            {
                Girth = 1.02f,
                Skin = Rgb(0.90f, 0.85f, 0.82f),
                Shoes = false,
            },
            ["Man_Drummer_Old"] = new ManLook
            {
                Height = 0.98f,
                Girth = 1.12f,
                Grey = 0.45f,
                Skin = Rgb(0.82f, 0.77f, 0.73f),
                Shoes = false,
            },
        };

        /// <summary>
        /// The women of the village on the library's body (Tools/blender/make_man.py, stage "person"): they come from the tailor one
        /// height, and are given their own here. Other differences (skin, age, build) are still to come (backlog N9).
        /// </summary>
        static readonly Dictionary<string, float> LibraryWomen = new Dictionary<string, float>
        {
            ["Woman_Saree"] = 1.00f,
            ["Woman_Stout"] = 0.97f,
            ["Woman_Young"] = 1.02f,
            ["Woman_Churidar"] = 1.01f,
            ["Woman_Nightie"] = 0.98f,
            ["Woman_SetMundu"] = 0.95f,
        };

        /// <summary>Anybody of the village as the game makes him or her, before the prefab is saved.</summary>
        static GameObject Somebody(string gen, GameObject human, string who, string look, Color dye)
        {
            if (LibraryMen.ContainsKey(who))
            {
                return LibraryMan(gen, human, who, look, dye);
            }

            GameObject person = CharacterFactory.CreatePerson(gen, who, look, dye);
            if (LibraryWomen.TryGetValue(who, out float height))
            {
                person.transform.localScale = Vector3.one * height;
            }

            return person;
        }

        static GameObject LibraryMan(string gen, GameObject human, string who, string look, Color dye)
        {
            ManLook man = LibraryMen[who];
            var person = (GameObject)Object.Instantiate(human);
            person.name = "PF_Person_" + look;
            person.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            var made = new Dictionary<Material, Material>();
            foreach (SkinnedMeshRenderer part in person.GetComponentsInChildren<SkinnedMeshRenderer>(true)) // also what he does not have on just now
            {
                DyePart(part, man, made, look, gen, dye);
                // The player is always near and always whole; a villager is mostly far off. He gets simpler shapes by his size on the screen, one step finer
                // than Unity would choose, for his clothes lie in layers (P-0071, P-0091).
                part.forceMeshLod = -1;
                part.meshLodSelectionBias = -1f;
            }
            Widen(gen, look, person, man.Girth);
            if (person.TryGetComponent(out MunduMovement moves))
            {
                moves.Widen(man.Girth);
            }

            person.transform.localScale = Vector3.one * man.Height;
            WearWhatHeHas(man, person); // nobody but the player changes his clothes by key
            if (man.Kaili != null && person.GetComponent<MunduMovement>())
            {
                person.AddComponent<VillageMundu>(); // the drummers have their hands full, and wear the mundu of a festival
            }

            return person;
        }

        static void WearWhatHeHas(ManLook man, GameObject person)
        {
            var worn = person.GetComponent<Mundu>();
            worn.Have(true, man.Shirt.HasValue);
            worn.Wear(man.Folded);
            worn.enabled = false;
        }
    }
}
