namespace Idukki.Rules.Display
{
    /// <summary>The line at the map's foot that says what the hands can do.</summary>
    public static class MapHelp
    {
        const string Between = "    ";

        public static string Words(string keyToClose, bool touch)
        {
            if (touch)
            {
                return "Drag to move" + Between + "Two fingers to zoom" + Between + "Tap to mark a spot";
            }

            return "Drag to move" + Between + "Wheel to zoom" + Between + "Click to mark a spot" + Between + keyToClose + " to close";
        }
    }
}
