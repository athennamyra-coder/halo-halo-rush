using System;
using UnityEngine;

namespace HaloHaloRush
{
    public static class CoinWallet
    {
        public const int YeloPrice = 30;
        public const int GatasPrice = 30;
        public const int FinalCost = YeloPrice + GatasPrice;
        public const string Symbol = "₱";

        const string BalanceKey = "HHR_Wallet";
        const string MigratedKey = "HHR_WalletMigrated";
        const string LegacyBankKey = "HHR_CoinBank";
        const string BestKey = "HHR_CoinBest_";
        const string TotalKey = "HHR_CoinTotal_";
        const string MasinopKey = "HHR_Masinop_";
        const string OwnedKey = "HHR_Owned_";
        const string EquippedKey = "HHR_EquippedPaint";
        const string YeloKey = "HHR_BoughtYelo";
        const string GatasKey = "HHR_BoughtGatas";
        const string SpentKey = "HHR_CoinsSpent";

        public static event Action<int> Changed;

        public static int Balance
        {
            get
            {
                Migrate();
                return PlayerPrefs.GetInt(BalanceKey, 0);
            }
        }

        public static int Spent => PlayerPrefs.GetInt(SpentKey, 0);

        static void Migrate()
        {
            if (PlayerPrefs.GetInt(MigratedKey, 0) == 1) return;
            PlayerPrefs.SetInt(MigratedKey, 1);
            int legacy = PlayerPrefs.GetInt(LegacyBankKey, 0);
            if (legacy > 0) PlayerPrefs.SetInt(BalanceKey, PlayerPrefs.GetInt(BalanceKey, 0) + legacy);
            PlayerPrefs.DeleteKey(LegacyBankKey);
        }

        public static void Add(int amount)
        {
            if (amount <= 0) return;
            int value = Balance + amount;
            PlayerPrefs.SetInt(BalanceKey, value);
            Changed?.Invoke(value);
        }

        public static bool CanAfford(int price) => Balance >= price;

        public static bool Spend(int price)
        {
            if (price < 0 || Balance < price) return false;
            int value = Balance - price;
            PlayerPrefs.SetInt(BalanceKey, value);
            PlayerPrefs.SetInt(SpentKey, Spent + price);
            PlayerPrefs.Save();
            Changed?.Invoke(value);
            return true;
        }

        public static void Save() => PlayerPrefs.Save();

        public static void RecordLevel(int level, int collected, int total)
        {
            if (collected > BestFor(level)) PlayerPrefs.SetInt(BestKey + level, collected);
            if (total > 0) PlayerPrefs.SetInt(TotalKey + level, total);
            if (total > 0 && collected >= total) PlayerPrefs.SetInt(MasinopKey + level, 1);
            PlayerPrefs.Save();
        }

        public static int BestFor(int level) => PlayerPrefs.GetInt(BestKey + level, 0);

        public static int TotalFor(int level) => PlayerPrefs.GetInt(TotalKey + level, 0);

        public static bool Masinop(int level) => PlayerPrefs.GetInt(MasinopKey + level, 0) == 1;

        public static bool Owns(string item) => GaragePaint.IsFree(item) || PlayerPrefs.GetInt(OwnedKey + item, 0) == 1;

        public static bool Buy(string item, int price)
        {
            if (Owns(item)) return true;
            if (!Spend(price)) return false;
            PlayerPrefs.SetInt(OwnedKey + item, 1);
            PlayerPrefs.Save();
            return true;
        }

        public static string EquippedPaint
        {
            get => PlayerPrefs.GetString(EquippedKey, GaragePaint.DefaultId);
            set
            {
                PlayerPrefs.SetString(EquippedKey, value);
                PlayerPrefs.Save();
                // Repaints the menu Vespa right away (KartColorApplier listens).
                GaragePaint.NotifyEquipped(value);
            }
        }

        public static bool YeloBought => PlayerPrefs.GetInt(YeloKey, 0) == 1;

        public static bool GatasBought => PlayerPrefs.GetInt(GatasKey, 0) == 1;

        public static bool FinalReady => YeloBought && GatasBought;

        public static int FinalStillNeeded => (YeloBought ? 0 : YeloPrice) + (GatasBought ? 0 : GatasPrice);

        public static bool FinalPending => SaveSystem.Stars(LevelCatalog.Levels.Length) == 0 && !FinalReady;

        public static bool PurchaseThreatensFinal(int price) => FinalPending && Balance - price < FinalStillNeeded;

        public static bool BuyYelo()
        {
            if (YeloBought) return true;
            if (!Spend(YeloPrice)) return false;
            PlayerPrefs.SetInt(YeloKey, 1);
            PlayerPrefs.Save();
            return true;
        }

        public static bool BuyGatas()
        {
            if (GatasBought) return true;
            if (!Spend(GatasPrice)) return false;
            PlayerPrefs.SetInt(GatasKey, 1);
            PlayerPrefs.Save();
            return true;
        }

        public static string Format(int amount) => Symbol + " " + amount;

        /// <summary>Fills the text tokens of a message: {coins}, {missing} and {player} (the player's name, see GameConstants).</summary>
        public static string Fill(string text, int missing = 0)
        {
            if (string.IsNullOrEmpty(text)) return text;
            return GameConstants.FillPlayer(text.Replace("{coins}", Balance.ToString()).Replace("{missing}", missing.ToString()));
        }

        public static void Reset()
        {
            PlayerPrefs.DeleteKey(BalanceKey);
            PlayerPrefs.DeleteKey(LegacyBankKey);
            PlayerPrefs.DeleteKey(YeloKey);
            PlayerPrefs.DeleteKey(GatasKey);
            PlayerPrefs.DeleteKey(SpentKey);
            PlayerPrefs.DeleteKey(EquippedKey);
            for (int i = 1; i <= LevelCatalog.Levels.Length; i++)
            {
                PlayerPrefs.DeleteKey(BestKey + i);
                PlayerPrefs.DeleteKey(TotalKey + i);
                PlayerPrefs.DeleteKey(MasinopKey + i);
            }
            foreach (var paint in GaragePaint.All) PlayerPrefs.DeleteKey(OwnedKey + paint.id);
            PlayerPrefs.Save();
            Changed?.Invoke(0);
        }
    }
}
