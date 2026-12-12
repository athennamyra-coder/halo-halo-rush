using UnityEngine;

namespace HaloHaloRush
{
    public static class ParticleFactory
    {
        static ParticleSystem Base(string name, Transform parent, Material material, int maxParticles)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var system = go.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = system.main;
            main.maxParticles = maxParticles;
            main.playOnAwake = false;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return system;
        }

        static Gradient Fade(Color color, float startAlpha = 1f)
        {
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(color, 0f), new GradientColorKey(color, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(startAlpha, 0.12f), new GradientAlphaKey(startAlpha * 0.6f, 0.6f), new GradientAlphaKey(0f, 1f) });
            return gradient;
        }

        public static ParticleSystem Dust(Transform parent, Color color)
        {
            var assets = GameAssets.Instance;
            var system = Base("DustTrail", parent, assets ? assets.dustMaterial : null, 60);
            var main = system.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.1f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.3f, 1.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.5f, 1.0f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.gravityModifier = -0.05f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startColor = color;
            var emission = system.emission;
            emission.rateOverTime = 0f;
            emission.rateOverDistance = 0f;
            var shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.25f;
            var colorOverLifetime = system.colorOverLifetime;
            colorOverLifetime.enabled = true;
            colorOverLifetime.color = Fade(Color.white, 0.55f);
            var size = system.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 1.8f));
            system.Play();
            return system;
        }

        public static ParticleSystem DriftSmoke(Transform parent)
        {
            var assets = GameAssets.Instance;
            var system = Base("DriftSmoke", parent, assets ? assets.particleSoft : null, 50);
            var main = system.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 0.9f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 1.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.4f, 0.8f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startColor = new Color(1f, 1f, 1f, 0.8f);
            var emission = system.emission;
            emission.rateOverTime = 0f;
            var shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 25f;
            shape.radius = 0.1f;
            shape.rotation = new Vector3(-90f, 0f, 0f);
            var colorOverLifetime = system.colorOverLifetime;
            colorOverLifetime.enabled = true;
            colorOverLifetime.color = Fade(Color.white, 0.6f);
            var size = system.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.5f, 1f, 2f));
            system.Play();
            return system;
        }

        public static ParticleSystem Sparks(Transform parent, Color color)
        {
            var assets = GameAssets.Instance;
            var system = Base("DriftSparks", parent, assets ? assets.particleSpark : null, 40);
            var main = system.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.15f, 0.35f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(3f, 6f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.14f);
            main.gravityModifier = 1.2f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startColor = color;
            var emission = system.emission;
            emission.rateOverTime = 0f;
            var shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 35f;
            shape.radius = 0.05f;
            shape.rotation = new Vector3(-60f, 180f, 0f);
            var renderer = system.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.lengthScale = 2.5f;
            renderer.velocityScale = 0.04f;
            system.Play();
            return system;
        }

        public static ParticleSystem PickupBurst(Vector3 position, Color color)
        {
            var assets = GameAssets.Instance;
            var system = Base("PickupBurst", null, assets ? assets.particleSpark : null, 40);
            system.transform.position = position;
            var main = system.main;
            main.duration = 0.5f;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.8f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2f, 6f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.15f, 0.35f);
            main.gravityModifier = 0.4f;
            main.startColor = new ParticleSystem.MinMaxGradient(color, Color.white);
            main.stopAction = ParticleSystemStopAction.Destroy;
            var emission = system.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 30) });
            var shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.4f;
            var colorOverLifetime = system.colorOverLifetime;
            colorOverLifetime.enabled = true;
            colorOverLifetime.color = Fade(Color.white);
            system.Play();
            return system;
        }

        public static ParticleSystem IdleSparkle(Transform parent, Color color)
        {
            var assets = GameAssets.Instance;
            var system = Base("Sparkle", parent, assets ? assets.particleSpark : null, 12);
            var main = system.main;
            main.loop = true;
            main.playOnAwake = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.2f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 0.6f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.2f);
            main.startColor = new ParticleSystem.MinMaxGradient(color, Color.white);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = system.emission;
            emission.rateOverTime = 7f;
            var shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.8f;
            var colorOverLifetime = system.colorOverLifetime;
            colorOverLifetime.enabled = true;
            colorOverLifetime.color = Fade(Color.white);
            system.Play();
            return system;
        }

        public static ParticleSystem BoostBurst(Transform parent)
        {
            var assets = GameAssets.Instance;
            var system = Base("BoostBurst", parent, assets ? assets.particleSpark : null, 40);
            var main = system.main;
            main.duration = 0.4f;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.3f, 0.6f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(4f, 9f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.1f, 0.25f);
            main.startColor = new ParticleSystem.MinMaxGradient(FiestaPalette.Cyan, FiestaPalette.Yellow);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = system.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 30) });
            var shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 20f;
            shape.rotation = new Vector3(0f, 180f, 0f);
            var renderer = system.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.lengthScale = 3f;
            return system;
        }

        public static ParticleSystem Ambient(Transform parent, bool leaves, Color tint)
        {
            var assets = GameAssets.Instance;
            var material = assets ? (leaves ? assets.particleLeaf : assets.particleSoft) : null;
            var system = Base(leaves ? "FallingLeaves" : "FloatingPollen", parent, material, leaves ? 45 : 70);
            var main = system.main;
            main.loop = true;
            main.playOnAwake = true;
            main.prewarm = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(6f, 10f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.1f, 0.5f);
            main.startSize = leaves ? new ParticleSystem.MinMaxCurve(0.25f, 0.45f) : new ParticleSystem.MinMaxCurve(0.05f, 0.12f);
            main.startRotation3D = leaves;
            if (leaves)
            {
                main.startRotationX = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                main.startRotationY = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                main.startRotationZ = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            }
            main.gravityModifier = leaves ? 0.02f : -0.003f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startColor = new ParticleSystem.MinMaxGradient(tint, Color.Lerp(tint, Color.white, 0.4f));
            var emission = system.emission;
            emission.rateOverTime = leaves ? 5f : 9f;
            var shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(60f, leaves ? 2f : 12f, 60f);
            shape.position = new Vector3(0f, leaves ? 14f : 3f, 10f);
            var noise = system.noise;
            noise.enabled = true;
            noise.strength = leaves ? 0.8f : 0.35f;
            noise.frequency = 0.3f;
            noise.quality = ParticleSystemNoiseQuality.Low;
            var rotation = system.rotationOverLifetime;
            rotation.enabled = leaves;
            if (leaves)
            {
                rotation.separateAxes = true;
                rotation.x = new ParticleSystem.MinMaxCurve(-1.5f, 1.5f);
                rotation.y = new ParticleSystem.MinMaxCurve(-1.5f, 1.5f);
                rotation.z = new ParticleSystem.MinMaxCurve(-1.5f, 1.5f);
            }
            var colorOverLifetime = system.colorOverLifetime;
            colorOverLifetime.enabled = true;
            colorOverLifetime.color = Fade(Color.white, 0.9f);
            var renderer = system.GetComponent<ParticleSystemRenderer>();
            if (leaves)
            {
                renderer.renderMode = ParticleSystemRenderMode.Mesh;
                renderer.mesh = MeshFactory.Pennant(1f, 1.4f, 0.04f);
                renderer.alignment = ParticleSystemRenderSpace.Local;
            }
            system.Play();
            return system;
        }
    }
}
