using UnityEngine;

namespace HaloHaloRush
{
    public class LandingDust : MonoBehaviour
    {
        public HubPlayer player;
        public Color dustColor = new Color(0.82f, 0.74f, 0.6f);

        ParticleSystem dust;

        void Start()
        {
            dust = ParticleFactory.Dust(transform, dustColor);
            var shape = dust.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.35f;
            shape.rotation = new Vector3(-90f, 0f, 0f);
            var main = dust.main;
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.25f, 0.6f);
            if (player)
            {
                player.OnLanded += impact => Puff(6 + Mathf.RoundToInt(impact * 14f));
                player.OnJumped += () => Puff(4);
            }
        }

        void Puff(int count)
        {
            if (!dust || !player) return;
            dust.transform.position = player.transform.position + Vector3.up * 0.05f;
            dust.Emit(count);
        }
    }
}
