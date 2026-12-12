using KartGame.KartSystems;
using UnityEngine;

namespace HaloHaloRush
{
    public static class KartLookup
    {
        public static ArcadeKart FromCollider(Collider other)
        {
            var body = other.attachedRigidbody;
            return body ? body.GetComponent<ArcadeKart>() : null;
        }
    }
}
