namespace HaloHaloRush
{
    public static class StoryLines
    {
        public const string FinaleLine = "Kumpleto na ang sangkap! Gawin na natin ang Halo-Halo!";

        static readonly string[] start =
        {
            "Kailangan natin ng pinipig sa baryo!",
            "Ngayon, nata de coco sa baybayin!",
            "Mangga naman sa palengke!",
            "Ube at saging sa fiesta!",
            FinaleLine
        };

        static readonly string[] startEnglish =
        {
            "We need pinipig from the village!",
            "Now, nata de coco from the beach!",
            "Next, mangoes from the market!",
            "Ube and bananas at the fiesta!",
            "We have all the ingredients! Let's make the Halo-Halo!"
        };

        static readonly string[] travel =
        {
            "Papunta sa baryo...",
            "Papunta sa baybayin...",
            "Papunta sa palengke...",
            "Papunta sa fiesta...",
            "Papunta sa plaza para sa Halo-Halo..."
        };

        static readonly string[] travelEnglish =
        {
            "Heading to the village...",
            "Heading to the beach...",
            "Heading to the market...",
            "Heading to the fiesta...",
            "Heading to the plaza for the Halo-Halo..."
        };

        static int Index(int level) => level < 1 ? 0 : level > start.Length ? start.Length - 1 : level - 1;

        public static string Start(int level) => start[Index(level)];

        public static string StartEnglish(int level) => startEnglish[Index(level)];

        public static string Travel(int level) => travel[Index(level)];

        public static string TravelEnglish(int level) => travelEnglish[Index(level)];
    }
}
