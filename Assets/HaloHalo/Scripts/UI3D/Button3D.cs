using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace HaloHaloRush
{
    public class Button3D : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler, IPointerClickHandler
    {
        public Action OnClick;
        public bool Interactable = true;
        public float hoverGrow = 0.05f;
        public float hoverBrighten = 0.25f;

        Transform body;
        MeshRenderer bodyRenderer;
        MeshRenderer rimRenderer;
        GameObject focusRing;
        Text3D label;
        Color baseColor;
        Vector3 baseScale;
        float hover;
        float pointer;
        float press;
        float punch;
        bool selected;
        bool hovered;
        bool pressed;
        MaterialPropertyBlock block;

        public Text3D Label => label;
        public Transform Body => body;
        public MeshRenderer BodyRenderer => bodyRenderer;
        public MeshRenderer RimRenderer => rimRenderer;
        public bool Selected => selected;
        public bool Hovered => hovered;
        public float HoverAmount => hover;
        public MenuNavigator3D Owner { get; set; }

        public static Button3D Create(string name, Transform parent, string text, Vector2 size, Color color, float fontSize = 5f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var button = go.AddComponent<Button3D>();
            button.Build(text, size, color, fontSize);
            MeshFactory.SetLayerRecursive(go, UIRig3D.Layer);
            return button;
        }

        void Build(string text, Vector2 size, Color color, float fontSize)
        {
            var assets = GameAssets.Instance;
            body = MeshFactory.CreateMeshObject("Body", MeshFactory.RoundedSlab(size.x, size.y, 0.28f, size.y * 0.32f), assets ? assets.panelMaterial : null, transform).transform;
            bodyRenderer = body.GetComponent<MeshRenderer>();
            var rim = MeshFactory.CreateMeshObject("Rim", MeshFactory.RoundedSlab(size.x + 0.14f, size.y + 0.14f, 0.18f, size.y * 0.36f), assets ? assets.panelEdgeMaterial : null, body);
            rim.transform.localPosition = new Vector3(0f, -0.03f, 0.08f);
            rimRenderer = rim.GetComponent<MeshRenderer>();
            focusRing = MeshFactory.CreateMeshObject("FocusRing", MeshFactory.RoundedSlab(size.x + 0.34f, size.y + 0.34f, 0.08f, size.y * 0.42f), assets && assets.goldMaterial ? assets.goldMaterial : assets ? assets.starGoldMaterial : null, body);
            focusRing.transform.localPosition = new Vector3(0f, -0.03f, 0.16f);
            focusRing.SetActive(false);
            label = Text3D.Create("Label", body, text, fontSize, Color.white, FiestaPalette.Ink, 3, 0.02f, true);
            label.transform.localPosition = new Vector3(0f, 0.02f, -0.2f);
            label.SetBold();
            var collider = gameObject.AddComponent<BoxCollider>();
            collider.size = new Vector3(size.x, size.y, 0.4f);
            baseColor = color;
            baseScale = Vector3.one;
            block = new MaterialPropertyBlock();
            ApplyColor(color);
        }

        public void SetColor(Color color)
        {
            baseColor = color;
            ApplyColor(color);
        }

        public void SetMaterials(Material bodyMaterial, Material rimMaterial)
        {
            if (bodyMaterial) bodyRenderer.sharedMaterial = bodyMaterial;
            if (rimMaterial) rimRenderer.sharedMaterial = rimMaterial;
        }

        public void SetFocusRingVisible(bool allowed)
        {
            if (!allowed && focusRing)
            {
                Destroy(focusRing);
                focusRing = null;
            }
        }

        void ApplyColor(Color color)
        {
            if (!bodyRenderer) return;
            block.SetColor("_BaseColor", color);
            bodyRenderer.SetPropertyBlock(block);
        }

        public void SetSelected(bool value, bool sound = true)
        {
            if (value && !selected && sound) GameAudio.Play(Sfx.Hover, 0.6f);
            selected = value;
        }

        public void SetHovered(bool value)
        {
            hovered = value;
        }

        public void SetPressed(bool value)
        {
            pressed = value && Interactable;
        }

        public void Press()
        {
            punch = 1f;
            pressed = false;
            if (!Interactable)
            {
                GameAudio.Play(Sfx.Locked);
                return;
            }
            GameAudio.Play(Sfx.Click);
            OnClick?.Invoke();
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (Owner) Owner.HandlePointerEnter(this);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (Owner) Owner.HandlePointerExit(this);
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (Owner && eventData.button == PointerEventData.InputButton.Left) Owner.HandlePointerDown(this);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (Owner && eventData.button == PointerEventData.InputButton.Left) Owner.HandlePointerUp(this);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (Owner && eventData.button == PointerEventData.InputButton.Left) Owner.HandlePointerClick(this);
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            hover = Mathf.MoveTowards(hover, selected ? 1f : 0f, dt * 6f);
            pointer = Mathf.MoveTowards(pointer, hovered ? 1f : 0f, dt * 8f);
            press = Mathf.MoveTowards(press, pressed ? 1f : 0f, dt * 14f);
            punch = Mathf.MoveTowards(punch, 0f, dt * 4f);
            float wobble = Mathf.Sin(punch * Mathf.PI * 3f) * punch * 0.08f;
            transform.localScale = baseScale * (1f + hover * hoverGrow + pointer * hoverGrow * 0.35f - press * 0.07f + wobble);
            body.localRotation = Quaternion.Euler(-hover * 8f * (1f - press), Mathf.Sin(Time.unscaledTime * 3f) * hover * 4f, 0f);
            body.localPosition = new Vector3(0f, 0f, -hover * 0.25f + press * 0.18f);
            if (focusRing && focusRing.activeSelf != (selected && Interactable)) focusRing.SetActive(selected && Interactable);
            Color lit = Color.Lerp(baseColor, Color.white, Mathf.Clamp01(hover * hoverBrighten + pointer * hoverBrighten * 0.5f));
            Color target = Interactable ? Color.Lerp(lit, baseColor * 0.6f, press) : Color.Lerp(baseColor, Color.gray, 0.6f);
            target.a = 1f;
            ApplyColor(target);
        }
    }
}
