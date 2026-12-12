using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HaloHaloRush
{
    [RequireComponent(typeof(Selectable))]
    public class UIButtonFeedback : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler, ISelectHandler, IDeselectHandler, ISubmitHandler, IPointerClickHandler
    {
        public float hoverScale = 1.05f;
        public float pressScale = 0.94f;
        public float speed = 14f;

        Selectable selectable;
        Vector3 baseScale;
        bool hovered;
        bool selected;
        bool pressed;
        float punch;

        void Awake()
        {
            selectable = GetComponent<Selectable>();
            baseScale = transform.localScale;
        }

        void OnDisable()
        {
            hovered = false;
            selected = false;
            pressed = false;
            transform.localScale = baseScale;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            hovered = true;
            if (selectable && selectable.IsInteractable() && EventSystem.current && EventSystem.current.currentSelectedGameObject != gameObject)
                EventSystem.current.SetSelectedGameObject(gameObject);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            hovered = false;
            pressed = false;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left) pressed = true;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            pressed = false;
        }

        public void OnSelect(BaseEventData eventData)
        {
            if (!selected) GameAudio.Play(Sfx.Hover, 0.5f);
            selected = true;
        }

        public void OnDeselect(BaseEventData eventData)
        {
            selected = false;
        }

        public void OnSubmit(BaseEventData eventData)
        {
            Clicked();
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left) Clicked();
        }

        void Clicked()
        {
            if (selectable && !selectable.IsInteractable()) return;
            punch = 1f;
            GameAudio.Play(Sfx.Click, 0.8f);
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (hovered && selectable && selectable.IsInteractable()) CursorManager.RequestIcon(CursorIcon.Hand);
            punch = Mathf.MoveTowards(punch, 0f, dt * 5f);
            float target = pressed ? pressScale : hovered || selected ? hoverScale : 1f;
            float wobble = Mathf.Sin(punch * Mathf.PI * 3f) * punch * 0.06f;
            Vector3 goal = baseScale * (target + wobble);
            transform.localScale = Vector3.Lerp(transform.localScale, goal, 1f - Mathf.Exp(-speed * dt));
        }
    }
}
