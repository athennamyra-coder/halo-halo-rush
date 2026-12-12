using UnityEngine;

namespace HaloHaloRush
{
    public class RainFX : MonoBehaviour
    {
        public float area = 36f;
        public float height = 14f;
        public float rate = 1400f;
        public float fallSpeed = 17f;
        public Color dropColor = new Color(0.78f, 0.84f, 0.95f, 0.38f);

        ParticleSystem rain;
        Transform follow;

        void Start()
        {
            var go = new GameObject("RainDrops");
            go.transform.SetParent(transform, false);
            rain = go.AddComponent<ParticleSystem>();
            rain.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = rain.main;
            main.duration = 1f;
            main.loop = true;
            main.startLifetime = height / fallSpeed * 1.2f;
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.025f, 0.04f);
            main.startColor = dropColor;
            main.maxParticles = 4000;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = 0f;
            var emission = rain.emission;
            emission.rateOverTime = rate;
            var shape = rain.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(area, 0.5f, area);
            var velocity = rain.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = new ParticleSystem.MinMaxCurve(-0.6f, -0.3f);
            velocity.y = new ParticleSystem.MinMaxCurve(-fallSpeed, -fallSpeed * 0.85f);
            velocity.z = new ParticleSystem.MinMaxCurve(0.2f, 0.5f);
            var collision = rain.collision;
            collision.enabled = false;
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.velocityScale = 0.045f;
            renderer.lengthScale = 1f;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            var assets = GameAssets.Instance;
            if (assets && assets.particleSoft) renderer.sharedMaterial = assets.particleSoft;
            rain.Play();
        }

        void LateUpdate()
        {
            if (!follow)
            {
                var cam = Camera.main;
                if (cam) follow = cam.transform;
            }
            if (!follow || !rain) return;
            Vector3 ahead = follow.position + new Vector3(follow.forward.x, 0f, follow.forward.z) * area * 0.3f;
            rain.transform.position = new Vector3(ahead.x, follow.position.y + height * 0.6f, ahead.z);
        }
    }
}
