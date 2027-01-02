using OpenWorld.People;
using Unity.Scripting.LifecycleManagement;

namespace Idukki.People
{
    /// <summary>
    /// What people say. Malayalam as it is spoken, written in Latin letters until the game can draw Malayalam script properly, with
    /// the meaning in English. Written by a non-speaker from common phrases: the owner should correct them.
    /// </summary>
    public static class Lines
    {
        [NoAutoStaticsCleanup]
        static readonly (string, string)[] AutoDriver =
        {
            ("Evidekka, chetta?", "Where to, brother?"),
            ("Auto veno?", "Need an auto?"),
            ("Keri irikku, vegam pokam.", "Get in, we will go quickly."),
            ("Meter itte pokoo.", "I go only by the meter."),
        };

        [NoAutoStaticsCleanup]
        static readonly (string, string)[] Shopkeeper =
        {
            ("Entha vende?", "What would you like?"),
            ("Chaya kudikkunno?", "Will you have some tea?"),
            ("Nalla choodu parippuvada undu.", "There are good hot parippuvada."),
            ("Pinne kanam.", "See you later."),
        };

        [NoAutoStaticsCleanup]
        static readonly (string, string)[] Police =
        {
            ("Evide pokunnu?", "Where are you going?"),
            ("License undo?", "Do you have a licence?"),
            ("Pathukke poyal mathi.", "Go slowly, that is enough."),
        };

        [NoAutoStaticsCleanup]
        static readonly (string, string)[] Bystander =
        {
            ("Namaskaram.", "Hello."),
            ("Sukhamano?", "How are you?"),
            ("Mazha varunnundu.", "Rain is coming."),
            ("Sookshichu ponam, valavu kooduthala.", "Go carefully, there are many bends."),
        };

        public static (string said, string means)[] For(Person.Role role) =>
            role == Person.Role.AutoDriver ? AutoDriver
            : role == Person.Role.Shopkeeper ? Shopkeeper
            : role == Person.Role.Police ? Police
            : Bystander;
    }
}
