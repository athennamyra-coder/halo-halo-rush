using System.Collections.Generic;

namespace HaloHaloRush
{
    public static class GameCredits
    {
        public class Entry
        {
            public int level;
            public string title;
            public string author;
            public string source;
            public string license;
            public string folder;

            public string Line => title + " by " + author + " (" + source + "), " + license;
        }

        public const string CcBy4 = "CC BY 4.0";
        public const string Sketchfab = "sketchfab.com";
        public const string AuthorUnknown = "[author on Sketchfab page]";

        public static readonly List<Entry> Models = new List<Entry>
        {
            new Entry { level = 2, title = "Beach Race Game Prototype Map", author = "Batuhan13", source = Sketchfab, license = CcBy4, folder = "beach-race-game-prototype-map" },
            new Entry { level = 2, title = "Beach Low Poly (Cartoon) FREE", author = "Mnydd", source = Sketchfab, license = CcBy4, folder = "beach-low-poly-cartoon-free" },
            new Entry { level = 2, title = "Coconut Tree", author = AuthorUnknown, source = Sketchfab, license = CcBy4, folder = "coconut-tree" },
            new Entry { level = 2, title = "Palm Tree Pack LOWPOLY", author = "sixonetwo", source = Sketchfab, license = CcBy4, folder = "palm-tree-pack-lowpoly" },
            new Entry { level = 2, title = "Animated Sea Shack", author = "3DBuilder", source = Sketchfab, license = CcBy4, folder = "animated-sea-shack" },
            new Entry { level = 2, title = "Canoe Outrigged", author = "dwiseftiaji", source = Sketchfab, license = CcBy4, folder = "canoe-outrigged" },
            new Entry { level = 2, title = "Wooden Boat", author = AuthorUnknown, source = Sketchfab, license = CcBy4, folder = "wooden-boat" },
            new Entry { level = 2, title = "Fishing net (Rede de pesca)", author = "Alex Martire", source = Sketchfab, license = CcBy4, folder = "fishing-net-rede-de-pesca" },
            new Entry { level = 2, title = "Jelly Cube", author = "Blackout927", source = Sketchfab, license = CcBy4, folder = "jelly-cube" },
            new Entry { level = 3, title = "Old Gas Station", author = "CGMeller", source = Sketchfab, license = CcBy4, folder = "old-gas-station" },
            new Entry { level = 3, title = "Low poly Market Stall pack", author = "assetfactory", source = Sketchfab, license = CcBy4, folder = "low-poly-market-stall-pack" },
            new Entry { level = 3, title = "Rusty Old Tropical Shop", author = "Nodeaxis Interactive", source = Sketchfab, license = CcBy4, folder = "rusty-old-tropical-shop" },
            new Entry { level = 3, title = "Low-Poly Fruit Box Assets", author = "Bowen154", source = Sketchfab, license = CcBy4, folder = "low-poly-fruit-box-assets" },
            new Entry { level = 3, title = "Game Ready Fruit Asset Pack", author = "Meerschaum Digital", source = Sketchfab, license = CcBy4, folder = "game-ready-fruit-asset-pack" },
            new Entry { level = 3, title = "Low Poly: Wooden Cart", author = "ClintonAbbott.Art", source = Sketchfab, license = CcBy4, folder = "low-poly-wooden-cart" },
            new Entry { level = 3, title = "Philippine Tricycle", author = "nexus", source = Sketchfab, license = CcBy4, folder = "philippine-tricycle" },
            new Entry { level = 3, title = "Lowpoly Traysikel/Tricycle", author = "wawa", source = Sketchfab, license = CcBy4, folder = "lowpoly-traysikeltricycle" },
            new Entry { level = 3, title = "Jeepney", author = AuthorUnknown, source = Sketchfab, license = CcBy4, folder = "jeepney" }
        };

        public static IEnumerable<string> LinesFor(int level)
        {
            foreach (var e in Models)
                if (e.level == level) yield return e.Line;
        }
    }
}
