using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HaloHaloRush
{
    public class RoadMinimap : MonoBehaviour
    {
        public const int MiniSize = 320;
        public const int FullSize = 860;
        public const float RotateZoom = 1.9f;

        static readonly Color PanelColor = new Color(0.12f, 0.07f, 0.22f, 1f);
        static readonly Color FrameColor = new Color(1f, 0.82f, 0.18f, 1f);
        static readonly Color InkColor = new Color(0.1f, 0.05f, 0.16f, 1f);
        static readonly Color PlayerColor = new Color(1f, 0.3f, 0.45f);
        static readonly Color StartColor = new Color(0.25f, 0.85f, 0.4f);
        static readonly Color CheckpointColor = new Color(0.3f, 0.75f, 1f);
        static readonly Color NextColor = new Color(1f, 0.85f, 0.15f);
        static readonly Color PassedColor = new Color(0.45f, 0.45f, 0.55f);
        static readonly Color BoostColor = new Color(0.2f, 0.95f, 1f);
        static readonly Color RampColor = new Color(1f, 0.55f, 0.15f);

        class Marker
        {
            public RectTransform rect;
            public Image image;
            public TextMeshProUGUI label;
            public Transform target;
            public Vector3 position;
            public float baseSize;
        }

        class MapView
        {
            public RectTransform frame;
            public RectTransform content;
            public float size;
            public Marker player;
            public readonly List<Marker> checkpoints = new List<Marker>();
            public readonly List<Marker> pickups = new List<Marker>();
            public readonly List<Marker> coins = new List<Marker>();
            public readonly List<Marker> statics = new List<Marker>();
        }

        public static RoadMinimap Instance { get; private set; }

        LevelManager manager;
        Rect area;
        Texture2D mapTexture;
        Canvas canvas;
        TMP_FontAsset font;
        MapView mini;
        MapView full;
        RectTransform miniRoot;
        RectTransform fullRoot;
        readonly List<IngredientPickup> pickups = new List<IngredientPickup>();
        readonly List<CoinCollectible> coinList = new List<CoinCollectible>();
        readonly List<Transform> boosts = new List<Transform>();
        readonly List<Transform> ramps = new List<Transform>();
        Transform finish;
        bool fullOpen;
        bool visible = true;
        bool pausedByMap;
        float previousTimeScale = 1f;

        public bool FullOpen => fullOpen;
        public Texture2D MapTexture => mapTexture;

        public static RoadMinimap Create(LevelManager manager)
        {
            if (!manager.track || manager.track.points.Count < 2) return null;
            var go = new GameObject("RoadMinimap");
            var map = go.AddComponent<RoadMinimap>();
            map.manager = manager;
            map.Build();
            return map;
        }

        void Awake()
        {
            Instance = this;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (pausedByMap) Time.timeScale = previousTimeScale;
            if (mapTexture) Destroy(mapTexture);
        }

        void Build()
        {
            var assets = GameAssets.Instance;
            font = assets ? assets.titleFont : null;
            var track = manager.track;
            track.Rebuild();
            mapTexture = RoadMapRenderer.Bake(track.points, track.closed, track.roadHalfWidth, 1024, assets ? assets.minimapMaterial : null, out area);

            if (manager.pickupRoot) pickups.AddRange(manager.pickupRoot.GetComponentsInChildren<IngredientPickup>());
            else pickups.AddRange(FindObjectsByType<IngredientPickup>(FindObjectsSortMode.None));
            coinList.AddRange(FindObjectsByType<CoinCollectible>(FindObjectsInactive.Include, FindObjectsSortMode.None));
            foreach (var pad in FindObjectsByType<BoostPadFeedback>(FindObjectsSortMode.None)) boosts.Add(pad.transform);
            foreach (var t in FindObjectsByType<Transform>(FindObjectsSortMode.None)) if (t.name == "JumpRamp") ramps.Add(t);
            var finishLine = FindAnyObjectByType<FinishLine>();
            finish = finishLine ? finishLine.transform : manager.startPoint;

            var canvasGo = new GameObject("RoadMapCanvas", typeof(RectTransform));
            canvasGo.transform.SetParent(transform, false);
            canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 40;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();
            if (!EventSystem.current && !FindAnyObjectByType<EventSystem>())
            {
                var es = new GameObject("EventSystem");
                es.AddComponent<EventSystem>();
                es.AddComponent<StandaloneInputModule>();
            }

            miniRoot = NewRect("Minimap", canvas.transform);
            miniRoot.anchorMin = miniRoot.anchorMax = new Vector2(1f, 1f);
            miniRoot.pivot = new Vector2(1f, 1f);
            miniRoot.anchoredPosition = new Vector2(-UILayout.SafeMargin, -UILayout.SafeMargin);
            miniRoot.sizeDelta = new Vector2(MiniSize, MiniSize);
            mini = BuildView(miniRoot, MiniSize, false);
            var hint = Label(miniRoot, "M: Mapa", 22f, Color.white, TextAlignmentOptions.Center);
            hint.rectTransform.anchorMin = hint.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            hint.rectTransform.anchoredPosition = new Vector2(0f, -22f);
            hint.rectTransform.sizeDelta = new Vector2(MiniSize, 34f);

            fullRoot = NewRect("FullMap", canvas.transform);
            fullRoot.anchorMin = Vector2.zero;
            fullRoot.anchorMax = Vector2.one;
            fullRoot.offsetMin = Vector2.zero;
            fullRoot.offsetMax = Vector2.zero;
            var dim = fullRoot.gameObject.AddComponent<Image>();
            dim.color = new Color(0.04f, 0.02f, 0.08f, 0.55f);
            dim.raycastTarget = false;
            var fullFrame = NewRect("Frame", fullRoot);
            fullFrame.anchorMin = fullFrame.anchorMax = new Vector2(0.5f, 0.5f);
            fullFrame.anchoredPosition = new Vector2(-170f, -10f);
            fullFrame.sizeDelta = new Vector2(FullSize, FullSize);
            full = BuildView(fullFrame, FullSize, true);
            var title = Label(fullRoot, "MAPA NG DAAN  -  " + manager.Level.Title, 46f, FrameColor, TextAlignmentOptions.Center);
            title.rectTransform.anchorMin = title.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            title.rectTransform.anchoredPosition = new Vector2(-170f, -46f);
            title.rectTransform.sizeDelta = new Vector2(1200f, 64f);
            var close = Label(fullRoot, "Pindutin ang M o Esc para isara", 26f, Color.white, TextAlignmentOptions.Center);
            close.rectTransform.anchorMin = close.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            close.rectTransform.anchoredPosition = new Vector2(-170f, 22f);
            close.rectTransform.sizeDelta = new Vector2(1200f, 40f);
            BuildLegend(fullRoot);
            fullRoot.gameObject.SetActive(false);
        }

        static RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        static Image AddImage(RectTransform rect, Sprite sprite, Color color, bool sliced = false)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
            image.raycastTarget = false;
            return image;
        }

        static void Stretch(RectTransform rect, float inset)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(inset, inset);
            rect.offsetMax = new Vector2(-inset, -inset);
        }

        TextMeshProUGUI Label(Transform parent, string text, float size, Color color, TextAlignmentOptions alignment)
        {
            var rect = NewRect("Label", parent);
            var tmp = rect.gameObject.AddComponent<TextMeshProUGUI>();
            if (font) tmp.font = font;
            tmp.text = text;
            tmp.fontSize = size;
            tmp.fontStyle = FontStyles.Bold;
            tmp.color = color;
            tmp.alignment = alignment;
            tmp.raycastTarget = false;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.outlineWidth = 0.28f;
            tmp.outlineColor = new Color32(26, 13, 41, 255);
            var material = tmp.fontMaterial;
            material.EnableKeyword(ShaderUtilities.Keyword_Underlay);
            material.SetColor(ShaderUtilities.ID_UnderlayColor, new Color(0f, 0f, 0f, 0.75f));
            material.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 0.6f);
            material.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -0.6f);
            material.SetFloat(ShaderUtilities.ID_UnderlayDilate, 0.35f);
            return tmp;
        }

        MapView BuildView(RectTransform frame, float size, bool large)
        {
            var view = new MapView { frame = frame, size = size };
            var shadow = NewRect("Shadow", frame);
            Stretch(shadow, -4f);
            shadow.anchoredPosition = new Vector2(10f, -10f);
            AddImage(shadow, MapSprites.Rounded, new Color(0f, 0f, 0f, 0.45f), true);
            var border = NewRect("Border", frame);
            Stretch(border, -8f);
            AddImage(border, MapSprites.Rounded, FrameColor, true);
            var inner = NewRect("Inner", frame);
            Stretch(inner, 0f);
            AddImage(inner, MapSprites.Rounded, PanelColor, true);
            var mask = inner.gameObject.AddComponent<Mask>();
            mask.showMaskGraphic = true;

            view.content = NewRect("Content", inner);
            view.content.anchorMin = view.content.anchorMax = new Vector2(0.5f, 0.5f);
            view.content.sizeDelta = new Vector2(size, size);
            var road = view.content.gameObject.AddComponent<RawImage>();
            road.texture = mapTexture;
            road.raycastTarget = false;

            float scale = large ? 1.6f : 1f;
            view.statics.Add(MakeMarker(view, "Finish", MapSprites.Checker, Color.white, 26f * scale, finish, null));
            if (manager.startPoint && manager.startPoint != finish) view.statics.Add(MakeMarker(view, "Start", MapSprites.Circle, StartColor, 22f * scale, manager.startPoint, "S"));
            foreach (var pad in boosts)
            {
                var m = MakeMarker(view, "Boost", MapSprites.Chevron, BoostColor, 20f * scale, pad, null);
                view.statics.Add(m);
            }
            foreach (var ramp in ramps) view.statics.Add(MakeMarker(view, "Ramp", MapSprites.Triangle, RampColor, 20f * scale, ramp, null));
            var cps = manager.Checkpoints;
            for (int i = 0; i < cps.Count; i++) view.checkpoints.Add(MakeMarker(view, "Checkpoint" + (i + 1), MapSprites.Circle, CheckpointColor, 26f * scale, cps[i].transform, (i + 1).ToString()));
            foreach (var c in coinList)
            {
                var m = MakeMarker(view, "Coin", MapSprites.Circle, new Color(1f, 0.82f, 0.18f), (c && c.value >= 5 ? 16f : 11f) * scale, c ? c.transform : null, null);
                m.rect.gameObject.SetActive(false);
                view.coins.Add(m);
            }
            foreach (var p in pickups) view.pickups.Add(MakeMarker(view, "Pickup", MapSprites.Circle, IngredientInfo.Color(manager.Level.Ingredient), 12f * scale, p ? p.transform : null, null));
            view.player = MakeMarker(view, "Player", MapSprites.Arrow, PlayerColor, 34f * scale, null, null);
            return view;
        }

        Marker MakeMarker(MapView view, string name, Sprite sprite, Color color, float size, Transform target, string label)
        {
            var rect = NewRect(name, view.content);
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(size, size);
            var image = AddImage(rect, sprite, color);
            var outline = rect.gameObject.AddComponent<Outline>();
            outline.effectColor = InkColor;
            outline.effectDistance = new Vector2(2.5f, -2.5f);
            var drop = rect.gameObject.AddComponent<Shadow>();
            drop.effectColor = new Color(0f, 0f, 0f, 0.5f);
            drop.effectDistance = new Vector2(3f, -3f);
            var marker = new Marker { rect = rect, image = image, target = target, baseSize = size, position = target ? target.position : Vector3.zero };
            if (!string.IsNullOrEmpty(label))
            {
                marker.label = Label(rect, label, size * 0.72f, Color.white, TextAlignmentOptions.Center);
                marker.label.rectTransform.sizeDelta = new Vector2(size * 1.4f, size * 1.4f);
            }
            if (target) Place(view, marker, target.position);
            if (name == "Boost" && target) rect.localRotation = Quaternion.Euler(0f, 0f, -target.eulerAngles.y);
            return marker;
        }

        void Place(MapView view, Marker marker, Vector3 world)
        {
            Vector2 uv = RoadMapRenderer.ToUv(area, world);
            marker.rect.anchoredPosition = new Vector2((uv.x - 0.5f) * view.size, (uv.y - 0.5f) * view.size);
        }

        void BuildLegend(RectTransform parent)
        {
            var panel = NewRect("Legend", parent);
            panel.anchorMin = panel.anchorMax = new Vector2(0.5f, 0.5f);
            panel.anchoredPosition = new Vector2(FullSize * 0.5f + 150f, -10f);
            panel.sizeDelta = new Vector2(300f, 470f);
            var border = NewRect("Border", panel);
            Stretch(border, -6f);
            AddImage(border, MapSprites.Rounded, FrameColor, true);
            var inner = NewRect("Inner", panel);
            Stretch(inner, 0f);
            AddImage(inner, MapSprites.Rounded, PanelColor, true);
            var heading = Label(panel, "ALAMAT", 32f, FrameColor, TextAlignmentOptions.Center);
            heading.rectTransform.anchorMin = heading.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            heading.rectTransform.anchoredPosition = new Vector2(0f, -32f);
            heading.rectTransform.sizeDelta = new Vector2(280f, 44f);
            var rows = new (Sprite sprite, Color color, string text)[]
            {
                (MapSprites.Arrow, PlayerColor, "Ikaw"),
                (MapSprites.Circle, StartColor, "Simula"),
                (MapSprites.Circle, NextColor, "Susunod na checkpoint"),
                (MapSprites.Circle, CheckpointColor, "Checkpoint"),
                (MapSprites.Circle, IngredientInfo.Color(manager.Level.Ingredient), "Sangkap"),
                (MapSprites.Chevron, BoostColor, "Boost pad"),
                (MapSprites.Triangle, RampColor, "Rampa"),
                (MapSprites.Checker, Color.white, "Finish")
            };
            for (int i = 0; i < rows.Length; i++)
            {
                float y = -88f - i * 48f;
                var icon = NewRect("Icon", panel);
                icon.anchorMin = icon.anchorMax = new Vector2(0f, 1f);
                icon.anchoredPosition = new Vector2(40f, y);
                icon.sizeDelta = new Vector2(30f, 30f);
                AddImage(icon, rows[i].sprite, rows[i].color);
                icon.gameObject.AddComponent<Outline>().effectColor = InkColor;
                var text = Label(panel, rows[i].text, 23f, Color.white, TextAlignmentOptions.Left);
                text.rectTransform.anchorMin = text.rectTransform.anchorMax = new Vector2(0f, 1f);
                text.rectTransform.pivot = new Vector2(0f, 0.5f);
                text.rectTransform.anchoredPosition = new Vector2(70f, y);
                text.rectTransform.sizeDelta = new Vector2(220f, 40f);
            }
        }

        public void SetVisible(bool value)
        {
            visible = value;
            if (!value && fullOpen) CloseFull();
            if (miniRoot) miniRoot.gameObject.SetActive(value);
        }

        public void OpenFull()
        {
            if (fullOpen) return;
            fullOpen = true;
            fullRoot.gameObject.SetActive(true);
            miniRoot.gameObject.SetActive(false);
            GameAudio.Play(Sfx.Whoosh, 0.5f, 1.2f);
            if (MapSettings.PauseOnFullMap && !manager.Paused)
            {
                pausedByMap = true;
                previousTimeScale = Time.timeScale;
                Time.timeScale = 0f;
                HaloKartInput.Locked = true;
            }
        }

        public void CloseFull()
        {
            if (!fullOpen) return;
            fullOpen = false;
            fullRoot.gameObject.SetActive(false);
            miniRoot.gameObject.SetActive(visible);
            GameAudio.Play(Sfx.Hover, 0.5f);
            if (pausedByMap)
            {
                pausedByMap = false;
                Time.timeScale = previousTimeScale;
                HaloKartInput.Locked = false;
            }
        }

        void Update()
        {
            if (!manager) return;
            bool canToggle = visible && !manager.Paused && manager.State != RaceState.Finished;
            if (Input.GetKeyDown(KeyCode.M) && canToggle)
            {
                if (fullOpen) CloseFull();
                else OpenFull();
            }
            if (fullOpen && manager.State == RaceState.Finished) CloseFull();
            if (fullOpen) Refresh(full, false);
            else if (visible) Refresh(mini, MapSettings.RotateMinimap);
        }

        void Refresh(MapView view, bool rotate)
        {
            var kart = manager.Kart;
            Vector3 kartPos = kart ? kart.transform.position : Vector3.zero;
            float yaw = kart ? kart.transform.eulerAngles.y : 0f;
            float t = Time.unscaledTime;

            Place(view, view.player, kartPos);
            view.player.rect.localRotation = Quaternion.Euler(0f, 0f, -yaw);
            if (rotate)
            {
                Vector2 uv = RoadMapRenderer.ToUv(area, kartPos);
                view.content.pivot = uv;
                view.content.anchoredPosition = Vector2.zero;
                view.content.localScale = Vector3.one * RotateZoom;
                view.content.localRotation = Quaternion.Euler(0f, 0f, yaw);
            }
            else
            {
                view.content.pivot = new Vector2(0.5f, 0.5f);
                view.content.anchoredPosition = Vector2.zero;
                view.content.localScale = Vector3.one;
                view.content.localRotation = Quaternion.identity;
            }
            Quaternion upright = Quaternion.Inverse(view.content.localRotation);
            float inverseScale = 1f / view.content.localScale.x;

            int next = manager.NextCheckpoint;
            for (int i = 0; i < view.checkpoints.Count; i++)
            {
                var m = view.checkpoints[i];
                bool isNext = i == next;
                bool passed = i < next;
                m.image.color = isNext ? NextColor : passed ? PassedColor : CheckpointColor;
                float pulse = isNext ? 1.25f + Mathf.Sin(t * 6f) * 0.15f : 1f;
                m.rect.localScale = Vector3.one * pulse * inverseScale;
                m.rect.localRotation = upright;
            }
            for (int i = 0; i < view.pickups.Count; i++)
            {
                var m = view.pickups[i];
                var pickup = i < pickups.Count ? pickups[i] : null;
                bool alive = pickup && !pickup.Collected;
                if (m.rect.gameObject.activeSelf != alive) m.rect.gameObject.SetActive(alive);
                if (!alive) continue;
                float glow = 0.85f + Mathf.Sin(t * 5f + i) * 0.2f;
                m.rect.localScale = Vector3.one * glow * inverseScale;
                var c = m.image.color;
                c.a = 0.75f + Mathf.Sin(t * 5f + i) * 0.25f;
                m.image.color = c;
            }
            for (int i = 0; i < view.coins.Count; i++)
            {
                var m = view.coins[i];
                var coin = i < coinList.Count ? coinList[i] : null;
                bool lit = CoinCollectible.HighlightOnMap && coin && coin.Available;
                if (m.rect.gameObject.activeSelf != lit) m.rect.gameObject.SetActive(lit);
                if (!lit) continue;
                m.rect.localScale = Vector3.one * (1f + Mathf.Sin(t * 7f + i) * 0.25f) * inverseScale;
            }
            foreach (var m in view.statics)
            {
                m.rect.localScale = Vector3.one * inverseScale;
                if (m.label) m.label.rectTransform.localRotation = Quaternion.identity;
                if (m.rect.name != "Boost") m.rect.localRotation = upright;
            }
            view.player.rect.localScale = Vector3.one * inverseScale;
            view.player.rect.SetAsLastSibling();
        }
    }
}
