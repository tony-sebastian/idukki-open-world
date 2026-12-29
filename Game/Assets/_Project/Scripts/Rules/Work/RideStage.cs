namespace Idukki.Rules.Work
{
    /// <summary>Where a driver who takes passengers is in his work.</summary>
    public enum RideStage
    {
        /// <summary>Not taking passengers.</summary>
        Off,

        /// <summary>Looking for somebody who wants a ride.</summary>
        Looking,

        /// <summary>Somebody waits: on the way to him.</summary>
        ToPassenger,

        /// <summary>Stopped beside him: he walks to the door and gets in.</summary>
        Boarding,

        /// <summary>Carrying him to where he wants to go.</summary>
        Carrying,
    }
}
