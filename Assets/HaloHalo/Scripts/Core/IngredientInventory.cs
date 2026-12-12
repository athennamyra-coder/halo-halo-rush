using System.Collections.Generic;
using UnityEngine;

namespace HaloHaloRush
{
    public static class IngredientInventory
    {
        public const int IngredientLevels = 5;

        public static int Amount(Ingredient ingredient) => SaveSystem.Pantry(ingredient);

        public static bool Has(Ingredient ingredient) => Amount(ingredient) > 0;

        public static bool LevelComplete(int level) => SaveSystem.Stars(level) > 0;

        public static int CompletedLevels
        {
            get
            {
                int count = 0;
                foreach (var level in LevelCatalog.Levels) if (LevelComplete(level.Number)) count++;
                return count;
            }
        }

        public static float Fill => CompletedLevels / (float)LevelCatalog.Levels.Length;

        public static bool CompleteFor(int finalLevel)
        {
            foreach (var level in LevelCatalog.Levels)
                if (level.Number < finalLevel && !Has(level.Ingredient)) return false;
            return true;
        }

        public static List<Ingredient> Collected()
        {
            var list = new List<Ingredient>();
            foreach (var level in LevelCatalog.Levels)
                if (Has(level.Ingredient) && !list.Contains(level.Ingredient)) list.Add(level.Ingredient);
            return list;
        }

        public static void Record(LevelInfo level, int collected)
        {
            if (level == null || collected <= 0) return;
            SaveSystem.RecordPantry(level.Ingredient, collected);
        }

        public static string Summary()
        {
            var parts = new List<string>();
            foreach (var level in LevelCatalog.Levels)
                parts.Add(IngredientInfo.Name(level.Ingredient) + " " + Amount(level.Ingredient));
            return string.Join("  ", parts);
        }
    }
}
