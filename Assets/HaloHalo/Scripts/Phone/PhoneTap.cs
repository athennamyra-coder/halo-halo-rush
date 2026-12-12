using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace HaloHaloRush
{
    /// <summary>
    /// Mouse/touch tap target for the phone. Unlike a Button it never becomes the selected UI object,
    /// so driving keys (Space = drift, arrows = steer) can never press or move it.
    /// </summary>
    public class PhoneTap : MonoBehaviour, IPointerClickHandler, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public Action onTap;
        public bool pressScale = true;

        Vector3 restScale = Vector3.one;
        bool pressed;

        void Awake()
        {
            restScale = transform.localScale;
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left) return;
            GameAudio.Play(Sfx.Click, 0.35f, 1.5f);
            onTap?.Invoke();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left) return;
            pressed = true;
            if (pressScale) transform.localScale = restScale * 0.94f;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            Release();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            Release();
        }

        void OnDisable()
        {
            Release();
        }

        void Release()
        {
            if (!pressed) return;
            pressed = false;
            transform.localScale = restScale;
        }
    }
}
