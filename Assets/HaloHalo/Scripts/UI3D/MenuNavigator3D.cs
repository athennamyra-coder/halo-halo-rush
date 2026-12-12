using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace HaloHaloRush
{
    public class MenuNavigator3D : MonoBehaviour
    {
        readonly List<Button3D> buttons = new List<Button3D>();
        int selected = -1;
        Vector3 lastMouse;
        float repeatTimer;
        Button3D pressedButton;
        Button3D hoveredButton;

        public Action OnBack;
        public bool InputEnabled = true;
        public bool escapeGoesBack;

        public Button3D SelectedButton => selected >= 0 && selected < buttons.Count ? buttons[selected] : null;

        static bool EventSystemDriven
        {
            get
            {
                var rig = UIRig3D.Instance;
                return EventSystem.current && rig && rig.Camera && rig.Camera.GetComponent<PhysicsRaycaster>();
            }
        }

        public void SetButtons(IEnumerable<Button3D> list, int defaultIndex = 0)
        {
            foreach (var button in buttons)
            {
                if (!button) continue;
                button.SetSelected(false);
                button.SetHovered(false);
                button.SetPressed(false);
                if (button.Owner == this) button.Owner = null;
            }
            buttons.Clear();
            buttons.AddRange(list);
            foreach (var button in buttons) if (button) button.Owner = this;
            selected = -1;
            pressedButton = null;
            hoveredButton = null;
            if (buttons.Count > 0) Select(Mathf.Clamp(defaultIndex, 0, buttons.Count - 1), false);
            lastMouse = Input.mousePosition;
        }

        public void Clear()
        {
            SetButtons(new Button3D[0]);
        }

        void Select(int index, bool sound)
        {
            if (index == selected) return;
            if (selected >= 0 && selected < buttons.Count && buttons[selected]) buttons[selected].SetSelected(false);
            selected = index;
            if (selected >= 0 && selected < buttons.Count && buttons[selected]) buttons[selected].SetSelected(true, sound);
        }

        public void HandlePointerEnter(Button3D button)
        {
            if (!InputEnabled) return;
            int index = buttons.IndexOf(button);
            if (index < 0) return;
            SetHover(button);
            Select(index, true);
        }

        public void HandlePointerExit(Button3D button)
        {
            if (hoveredButton == button) SetHover(null);
            if (pressedButton == button) button.SetPressed(false);
        }

        public void HandlePointerDown(Button3D button)
        {
            if (!InputEnabled || buttons.IndexOf(button) < 0) return;
            pressedButton = button;
            button.SetPressed(true);
        }

        public void HandlePointerUp(Button3D button)
        {
            button.SetPressed(false);
            if (pressedButton == button) pressedButton = null;
        }

        public void HandlePointerClick(Button3D button)
        {
            if (!InputEnabled) return;
            int index = buttons.IndexOf(button);
            if (index < 0) return;
            Select(index, false);
            button.Press();
        }

        void SetHover(Button3D button)
        {
            if (hoveredButton == button) return;
            if (hoveredButton) hoveredButton.SetHovered(false);
            hoveredButton = button;
            if (hoveredButton) hoveredButton.SetHovered(true);
        }

        void Update()
        {
            if (!InputEnabled || buttons.Count == 0) return;
            var rig = UIRig3D.Instance;

            if (rig && !EventSystemDriven) HandleMouse(rig);

            repeatTimer -= Time.unscaledDeltaTime;
            float vertical = Input.GetAxisRaw("Vertical");
            float horizontal = Input.GetAxisRaw("Horizontal");
            int step = 0;
            if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D)) step = 1;
            else if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A)) step = -1;
            else if (repeatTimer <= 0f && (Mathf.Abs(vertical) > 0.6f || Mathf.Abs(horizontal) > 0.6f) && !Input.anyKey)
            {
                step = (vertical < -0.6f || horizontal > 0.6f) ? 1 : -1;
            }
            if (step != 0)
            {
                repeatTimer = 0.25f;
                int next = selected;
                for (int i = 0; i < buttons.Count; i++)
                {
                    next = (next + step + buttons.Count) % buttons.Count;
                    if (buttons[next] && buttons[next].gameObject.activeInHierarchy) break;
                }
                Select(next, true);
            }

            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.JoystickButton0))
            {
                var button = SelectedButton;
                if (button) button.Press();
                return;
            }

            if (Input.GetKeyDown(KeyCode.Backspace) || Input.GetKeyDown(KeyCode.JoystickButton1) || (escapeGoesBack && Input.GetKeyDown(KeyCode.Escape)))
            {
                OnBack?.Invoke();
            }
        }

        void HandleMouse(UIRig3D rig)
        {
            if ((Input.mousePosition - lastMouse).sqrMagnitude > 4f)
            {
                lastMouse = Input.mousePosition;
                int hit = RaycastButton(rig);
                SetHover(hit >= 0 ? buttons[hit] : null);
                if (hit >= 0) Select(hit, true);
            }

            if (Input.GetMouseButtonDown(0))
            {
                int hit = RaycastButton(rig);
                if (hit >= 0)
                {
                    Select(hit, false);
                    pressedButton = buttons[hit];
                    pressedButton.SetPressed(true);
                }
            }

            if (Input.GetMouseButtonUp(0) && pressedButton)
            {
                var button = pressedButton;
                pressedButton = null;
                button.SetPressed(false);
                int hit = RaycastButton(rig);
                if (hit >= 0 && buttons[hit] == button) button.Press();
            }
        }

        int RaycastButton(UIRig3D rig)
        {
            Ray ray = rig.Camera.ScreenPointToRay(Input.mousePosition);
            if (Physics.Raycast(ray, out RaycastHit hit, 60f, 1 << UIRig3D.Layer, QueryTriggerInteraction.Collide))
            {
                var button = hit.collider.GetComponentInParent<Button3D>();
                if (button) return buttons.IndexOf(button);
            }
            return -1;
        }
    }
}
