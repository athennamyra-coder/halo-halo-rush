using UnityEngine;

namespace HaloHaloRush
{
    public enum SurfaceKind
    {
        Grass,
        Dirt,
        Wood,
        Stone
    }

    public static class HubSurface
    {
        public static SurfaceKind Classify(Collider collider)
        {
            if (!collider) return SurfaceKind.Grass;
            var marker = collider.GetComponent<SurfaceTag>();
            if (marker) return marker.kind;
            string name = collider.name.ToLowerInvariant();
            if (name.Contains("gravel") || name.Contains("pebble") || name.Contains("concrete") || name.Contains("stone") || name.Contains("tile") || name.Contains("rock")) return SurfaceKind.Stone;
            if (name.Contains("dirt") || name.Contains("road") || name.Contains("pond") || name.Contains("mud")) return SurfaceKind.Dirt;
            if (name.Contains("bld") || name.Contains("wood") || name.Contains("plank") || name.Contains("barn") || name.Contains("farmhouse") || name.Contains("crate") || name.Contains("garage")) return SurfaceKind.Wood;
            return SurfaceKind.Grass;
        }

        public static Sfx Footstep(SurfaceKind kind)
        {
            switch (kind)
            {
                case SurfaceKind.Dirt: return Sfx.FootDirt;
                case SurfaceKind.Wood: return Sfx.FootWood;
                case SurfaceKind.Stone: return Sfx.FootStone;
                default: return Sfx.FootGrass;
            }
        }
    }
}
