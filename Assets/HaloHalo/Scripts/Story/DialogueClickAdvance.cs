using UnityEngine;
using UnityEngine.EventSystems;

namespace HaloHaloRush
{
    public class DialogueClickAdvance : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
    {
        bool hovered;

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left) return;
            var dialogue = DialogueUI.Instance;
            if (dialogue) dialogue.Advance();
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            hovered = true;
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            hovered = false;
        }

        void OnDisable()
        {
            hovered = false;
        }

        void Update()
        {
            if (hovered) CursorManager.RequestIcon(CursorIcon.Hand);
        }
    }
}
