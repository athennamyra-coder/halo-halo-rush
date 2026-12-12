using System.Collections.Generic;
using UnityEngine;

namespace HaloHaloRush
{
    public class Spinner : MonoBehaviour
    {
        public Vector3 axis = Vector3.up;
        public float speed = 90f;
        public float bobHeight = 0.25f;
        public float bobSpeed = 2f;
        public bool unscaled;
        Vector3 origin;
        float phase;

        void Start()
        {
            origin = transform.localPosition;
            phase = Random.value * 6f;
        }

        void Update()
        {
            float dt = unscaled ? Time.unscaledDeltaTime : Time.deltaTime;
            float time = unscaled ? Time.unscaledTime : Time.time;
            transform.Rotate(axis, speed * dt, Space.Self);
            if (bobHeight > 0f) transform.localPosition = origin + Vector3.up * Mathf.Sin(time * bobSpeed + phase) * bobHeight;
        }
    }
}
