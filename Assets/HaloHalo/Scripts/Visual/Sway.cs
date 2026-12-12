using System.Collections.Generic;
using UnityEngine;

namespace HaloHaloRush
{
    public class Sway : MonoBehaviour
    {
        public float angle = 3f;
        public float speed = 1.2f;
        Quaternion origin;
        float phase;

        void Start()
        {
            origin = transform.localRotation;
            phase = Random.value * 6f;
        }

        void Update()
        {
            transform.localRotation = origin * Quaternion.Euler(Mathf.Sin(Time.time * speed + phase) * angle, 0f, Mathf.Cos(Time.time * speed * 0.8f + phase) * angle);
        }
    }
}
