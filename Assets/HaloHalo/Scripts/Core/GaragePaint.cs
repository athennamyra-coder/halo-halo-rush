using System;
using System.Collections.Generic;
using UnityEngine;

namespace HaloHaloRush
{
    /// <summary>
    /// Garage paints for the Vespa. The list comes from the KartColorData asset (Resources/KartColors.asset);
    /// the choice is saved in PlayerPrefs by CoinWallet.EquippedPaint. KartColorApplier paints the karts.
    /// </summary>
    public static class GaragePaint
    {
        public const string DefaultId = "paint_classic";

        public class Paint
        {
            public string id;
            public string name;
            public int price;
            public Color color;
            public bool unlock;
            public bool free;
            public KartColorData.KartColor data;
        }

        /// <summary>Raised whenever a paint is equipped (garage "Gamitin" or a purchase), with its id.</summary>
        public static event Action<string> EquippedChanged;

        static List<Paint> all;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            all = null;
            EquippedChanged = null;
        }

        /// <summary>Every paint, in garage order.</summary>
        public static List<Paint> All
        {
            get
            {
                if (all == null) all = Build();
                return all;
            }
        }

        static List<Paint> Build()
        {
            var data = KartColorData.Load();
            var source = data && data.colors.Count > 0 ? data.colors : KartColorData.Defaults();
            var list = new List<Paint>();
            foreach (var c in source)
            {
                if (c == null || string.IsNullOrEmpty(c.id)) continue;
                list.Add(new Paint
                {
                    id = c.id,
                    name = string.IsNullOrEmpty(c.displayName) ? c.id : c.displayName,
                    price = c.price,
                    color = c.color,
                    unlock = c.specialUnlock,
                    free = c.unlocked || c.id == DefaultId,
                    data = c
                });
            }
            return list;
        }

        public static Paint Find(string id)
        {
            foreach (var p in All) if (p.id == id) return p;
            return All[0];
        }

        /// <summary>Owned without buying (Classic Asul, or any color marked Unlocked in KartColors).</summary>
        public static bool IsFree(string id)
        {
            if (id == DefaultId) return true;
            foreach (var p in All) if (p.id == id) return p.free;
            return false;
        }

        /// <summary>Called by CoinWallet when the equipped paint is saved.</summary>
        public static void NotifyEquipped(string id)
        {
            EquippedChanged?.Invoke(id);
        }

        /// <summary>Paints a kart with the equipped color (adds a KartColorApplier if it has none).</summary>
        public static void Apply(GameObject kart)
        {
            KartColorApplier.ApplyTo(kart);
        }
    }
}
