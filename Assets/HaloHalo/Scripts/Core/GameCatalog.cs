using UnityEngine;

namespace HaloHaloRush
{
    public enum Ingredient
    {
        Pinipig = 0,
        NataDeCoco = 1,
        Mango = 2,
        Ube = 3,
        Banana = 4
    }

    public static class IngredientInfo
    {
        public const int Count = 5;

        static readonly string[] names = { "Pinipig", "Nata de Coco", "Mango", "Ube", "Banana" };

        static readonly Color[] colors =
        {
            new Color(0.96f, 0.84f, 0.55f),
            new Color(0.80f, 0.95f, 1.00f),
            new Color(1.00f, 0.72f, 0.12f),
            new Color(0.58f, 0.32f, 0.82f),
            new Color(1.00f, 0.90f, 0.25f)
        };

        public static string Name(Ingredient ingredient) => names[(int)ingredient];

        public static Color Color(Ingredient ingredient) => colors[(int)ingredient];

        public static string Hex(Ingredient ingredient) => ColorUtility.ToHtmlStringRGB(colors[(int)ingredient]);
    }

    public enum TrackLayout
    {
        Oval,
        Winding,
        Country,
        Mountain
    }

    public enum Theme
    {
        Baryo,
        Niyugan,
        Manggahan,
        UbeHills,
        FiestaPlaza
    }

    public class LevelInfo
    {
        public int Number;
        public string SceneName;
        public string Title;
        public string Subtitle;
        public Ingredient Ingredient;
        public int Required;
        public int Placed;
        public float TimeLimit;
        public int Checkpoints;
        public int Obstacles;
        public int BoostPads;
        public int Ramps;
        public TrackLayout Layout;
        public bool Reversed;
        public Theme Theme;
        public Color SkyTop;
        public Color SkyHorizon;
        public Color SunColor;
        public Vector3 SunEuler;
        public Color FogColor;
        public string IntroCard;
        public string PickupMessage;
        public int Coins;

        public float ThreeStarTime => TimeLimit * 0.45f;
        public float TwoStarTime => TimeLimit * 0.25f;

        public int StarsFor(float timeLeft)
        {
            if (timeLeft >= ThreeStarTime) return 3;
            if (timeLeft >= TwoStarTime) return 2;
            return 1;
        }
    }

    public static class LevelCatalog
    {
        public const string MainMenuScene = "MainMenu";
        public const string HubScene = "Hub_BarangayFarm";
        public const string GameTitle = "Halo-Halo Rush: Fiesta Run";

        public static readonly LevelInfo[] Levels =
        {
            new LevelInfo
            {
                Number = 1, SceneName = "Level1_Baryo", Title = "Baryo sa Umaga", Subtitle = "Gather pinipig along the forest road",
                Ingredient = Ingredient.Pinipig, Required = 6, Placed = 6, TimeLimit = 90f, Checkpoints = 4, Obstacles = 9, BoostPads = 3, Ramps = 0,
                Layout = TrackLayout.Oval, Reversed = false, Theme = Theme.Baryo,
                SkyTop = new Color(0.22f, 0.52f, 0.98f), SkyHorizon = new Color(0.80f, 0.90f, 1.00f), SunColor = new Color(1.00f, 0.88f, 0.70f),
                SunEuler = new Vector3(34f, 55f, 0f), FogColor = new Color(0.84f, 0.90f, 0.96f)
            },
            new LevelInfo
            {
                Number = 2, SceneName = "Level2_Niyugan", Title = "Baybayin", Subtitle = "Scoop nata de coco along the shore",
                Ingredient = Ingredient.NataDeCoco, Required = 10, Placed = 12, TimeLimit = 150f, Checkpoints = 5, Obstacles = 14, BoostPads = 3, Ramps = 0,
                Layout = TrackLayout.Winding, Reversed = false, Theme = Theme.Niyugan,
                SkyTop = new Color(0.30f, 0.46f, 0.82f), SkyHorizon = new Color(1.00f, 0.74f, 0.48f), SunColor = new Color(1.00f, 0.78f, 0.52f),
                SunEuler = new Vector3(17f, 250f, 0f), FogColor = new Color(0.98f, 0.82f, 0.66f),
                IntroCard = "Level 2: Baybayin – Kolektahin ang 10 nata de coco!", PickupMessage = "Nakuha mo ang nata de coco!", Coins = 36
            },
            new LevelInfo
            {
                Number = 3, SceneName = "Level3_Manggahan", Title = "Palengke Panic", Subtitle = "Grab sweet mangoes in the busy palengke",
                Ingredient = Ingredient.Mango, Required = 12, Placed = 15, TimeLimit = 110f, Checkpoints = 4, Obstacles = 10, BoostPads = 0, Ramps = 0,
                Layout = TrackLayout.Country, Reversed = false, Theme = Theme.Manggahan,
                SkyTop = new Color(0.52f, 0.58f, 0.66f), SkyHorizon = new Color(0.8f, 0.82f, 0.84f), SunColor = new Color(0.86f, 0.9f, 0.96f),
                SunEuler = new Vector3(55f, 120f, 0f), FogColor = new Color(0.72f, 0.75f, 0.78f),
                IntroCard = "Level 3: Palengke Panic – Kolektahin ang 12 mangga!", PickupMessage = "Nakuha mo ang mangga!"
            },
            new LevelInfo
            {
                Number = 4, SceneName = "Level4_UbeHills", Title = "Barangay Fiesta", Subtitle = "Find purple ube before the parade",
                Ingredient = Ingredient.Ube, Required = 9, Placed = 12, TimeLimit = 150f, Checkpoints = 6, Obstacles = 10, BoostPads = 4, Ramps = 1,
                Layout = TrackLayout.Mountain, Reversed = false, Theme = Theme.UbeHills,
                SkyTop = new Color(0.42f, 0.42f, 0.88f), SkyHorizon = new Color(0.98f, 0.76f, 0.86f), SunColor = new Color(1.00f, 0.84f, 0.80f),
                SunEuler = new Vector3(28f, 200f, 0f), FogColor = new Color(0.86f, 0.76f, 0.90f)
            },
            new LevelInfo
            {
                Number = 5, SceneName = "Level5_MushroomCity", Title = "Fiesta Finale", Subtitle = "The secret last run for saging na saba",
                Ingredient = Ingredient.Banana, Required = 10, Placed = 13, TimeLimit = 125f, Checkpoints = 6, Obstacles = 12, BoostPads = 4, Ramps = 2,
                Layout = TrackLayout.Country, Reversed = true, Theme = Theme.FiestaPlaza,
                SkyTop = new Color(0.32f, 0.38f, 0.82f), SkyHorizon = new Color(1.00f, 0.66f, 0.50f), SunColor = new Color(1.00f, 0.76f, 0.56f),
                SunEuler = new Vector3(16f, 250f, 0f), FogColor = new Color(0.98f, 0.76f, 0.66f)
            }
        };

        public static LevelInfo Get(int number) => Levels[Mathf.Clamp(number - 1, 0, Levels.Length - 1)];

        public static LevelInfo FindByScene(string sceneName)
        {
            foreach (var level in Levels)
                if (level.SceneName == sceneName) return level;
            return null;
        }
    }

    public static class FiestaPalette
    {
        public static readonly Color Pink = new Color(1.00f, 0.25f, 0.62f);
        public static readonly Color Yellow = new Color(1.00f, 0.84f, 0.12f);
        public static readonly Color Green = new Color(0.20f, 0.80f, 0.36f);
        public static readonly Color Purple = new Color(0.56f, 0.30f, 0.90f);
        public static readonly Color Cyan = new Color(0.16f, 0.76f, 0.92f);
        public static readonly Color Orange = new Color(1.00f, 0.52f, 0.16f);
        public static readonly Color Cream = new Color(1.00f, 0.97f, 0.90f);
        public static readonly Color Ink = new Color(0.20f, 0.08f, 0.26f);

        public static readonly Color[] Bunting = { Pink, Yellow, Green, Purple, Cyan, Orange };
    }
}
