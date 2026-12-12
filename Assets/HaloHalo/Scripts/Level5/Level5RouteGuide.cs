using System.Collections.Generic;
using KartGame.KartSystems;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HaloHaloRush
{
    public class Level5RouteGuide : MonoBehaviour
    {
        public TrackPath track;
        public FinalShopPurchase shop;
        public Collider shopTrigger;
        public float startDistance;
        public float[] checkpointDistances = new float[0];
        public float shopDistance;
        public float finishDistance;
        public float lookAhead = 14f;
        public float searchWindow = 28f;
        public float flipRespawnTime = 2.5f;
        public float fallDepth = 6f;
        public string wrongWayText = "MALI ANG DAAN! BUMALIK";
        public string wrongWayPrompt = "MALI ANG DAAN! BUMALIK - sundan ang arrow.";
        public string stuckPrompt = "Naipit? Pindutin ang R para bumalik sa daan.";
        public string shopOpenPrompt = "Halo-Halo shop sa unahan! Magmaneho papasok para bumili ng yelo at gatas.";

        static readonly Color WrongColor = new Color(1f, 0.28f, 0.2f);
        static readonly Color ShopColor = new Color(1f, 0.32f, 0.62f);
        static readonly Color NextColor = new Color(1f, 0.85f, 0.15f);
        static readonly Color DoneColor = new Color(0.45f, 0.45f, 0.55f);
        static readonly Color InkColor = new Color(0.1f, 0.05f, 0.16f, 1f);

        class MapView
        {
            public RectTransform content;
            public RectTransform player;
            public RectTransform finish;
            public RectTransform halo;
            public RectTransform shop;
            public Image shopImage;
        }

        readonly List<Vector3> points = new List<Vector3>();
        readonly List<float> cumulative = new List<float>();
        readonly List<MapView> views = new List<MapView>();
        float length;
        float progress;
        float bestProgress;
        bool tracking;
        Vector3 lastPosition;
        float wrongTimer;
        bool wrongWay;
        float nextWrongFlash;
        float flipTimer;
        float stuckTimer;
        float nextStuckHint;
        bool shopAnnounced;
        bool mapBuilt;
        Rect mapArea;
        RectTransform guideArrow;
        TextMeshProUGUI guideLabel;

        public static Level5RouteGuide Instance { get; private set; }
        public float Progress => progress;
        public bool WrongWay => wrongWay;
        public float RouteLength => length;

        void Awake()
        {
            Instance = this;
            BuildRoute();
            progress = startDistance;
            bestProgress = startDistance;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void Start()
        {
            ApplyShopGate();
        }

        void BuildRoute()
        {
            points.Clear();
            cumulative.Clear();
            length = 0f;
            if (!track || track.points.Count < 2) return;
            points.AddRange(track.points);
            cumulative.Add(0f);
            float total = 0f;
            for (int i = 1; i <= points.Count; i++)
            {
                total += Vector3.Distance(points[i - 1], points[i % points.Count]);
                cumulative.Add(total);
            }
            length = total;
        }

        float Wrap(float value)
        {
            return Mathf.Repeat(value + length * 0.5f, length) - length * 0.5f;
        }

        float Mod(float value)
        {
            return Mathf.Repeat(value, length);
        }

        public Vector3 Sample(float distance, out Vector3 forward)
        {
            forward = Vector3.forward;
            if (points.Count < 2) return transform.position;
            float d = Mod(distance);
            int low = 0;
            int high = cumulative.Count - 1;
            while (low < high - 1)
            {
                int mid = (low + high) / 2;
                if (cumulative[mid] <= d) low = mid;
                else high = mid;
            }
            Vector3 a = points[low % points.Count];
            Vector3 b = points[(low + 1) % points.Count];
            float span = Mathf.Max(0.0001f, cumulative[low + 1] - cumulative[low]);
            Vector3 flat = b - a;
            flat.y = 0f;
            forward = flat.sqrMagnitude > 0.0001f ? flat.normalized : Vector3.forward;
            return Vector3.Lerp(a, b, (d - cumulative[low]) / span);
        }

        float Closest(Vector3 position, float around, float window)
        {
            float best = float.MaxValue;
            float bestDistance = Mod(around);
            int n = points.Count;
            for (int i = 0; i < n; i++)
            {
                Vector3 a = points[i];
                Vector3 b = points[(i + 1) % n];
                Vector3 ab = b - a;
                float t = Mathf.Clamp01(Vector3.Dot(position - a, ab) / Mathf.Max(0.0001f, ab.sqrMagnitude));
                float d = cumulative[i] + (cumulative[i + 1] - cumulative[i]) * t;
                if (window < length * 0.5f && Mathf.Abs(Wrap(d - around)) > window) continue;
                Vector3 delta = position - (a + ab * t);
                float score = delta.x * delta.x + delta.z * delta.z + delta.y * delta.y * 4f;
                if (score < best)
                {
                    best = score;
                    bestDistance = d;
                }
            }
            return bestDistance;
        }

        void UpdateProgress(ArcadeKart kart)
        {
            Vector3 position = kart.transform.position;
            if (!tracking || (position - lastPosition).sqrMagnitude > 144f)
            {
                float found = Closest(position, progress, length);
                progress += Wrap(found - Mod(progress));
                bestProgress = progress;
                tracking = true;
                wrongTimer = 0f;
            }
            else
            {
                float found = Closest(position, progress, searchWindow);
                progress += Wrap(found - Mod(progress));
                bestProgress = Mathf.Max(bestProgress, progress);
            }
            lastPosition = position;
        }

        bool NextTarget(LevelManager manager, out float distance, out string label, out int kind)
        {
            int next = manager.NextCheckpoint;
            if (next < checkpointDistances.Length)
            {
                distance = checkpointDistances[next];
                label = "CP" + (next + 1);
                kind = 0;
                return true;
            }
            if (shop && !CoinWallet.FinalReady)
            {
                distance = shopDistance;
                label = "SHOP";
                kind = 1;
                return true;
            }
            distance = finishDistance;
            label = "FINISH";
            kind = 2;
            return true;
        }

        void ApplyShopGate()
        {
            var manager = LevelManager.Instance;
            bool open = manager && manager.NextCheckpoint >= manager.Checkpoints.Count;
            if (shopTrigger && shopTrigger.enabled != open) shopTrigger.enabled = open;
            if (shop && shop.enabled != open && !FinalShopPurchase.IsOpen) shop.enabled = open;
            if (open && !shopAnnounced && manager && manager.State == RaceState.Racing)
            {
                shopAnnounced = true;
                if (!CoinWallet.FinalReady) DirectionPrompt.Show(shopOpenPrompt, 4f);
            }
        }

        void Update()
        {
            var manager = LevelManager.Instance;
            ApplyShopGate();
            if (!manager || !manager.Kart || length <= 0f) return;
            var kart = manager.Kart;
            UpdateProgress(kart);
            if (manager.State != RaceState.Racing || manager.Paused || manager.Talking)
            {
                wrongTimer = 0f;
                stuckTimer = 0f;
                flipTimer = 0f;
                return;
            }
            float dt = Time.deltaTime;
            Vector3 routePoint = Sample(progress, out Vector3 routeForward);
            Vector3 velocity = kart.Rigidbody.linearVelocity;
            velocity.y = 0f;
            float speed = velocity.magnitude;
            Vector3 facing = kart.transform.forward;
            facing.y = 0f;
            facing = facing.sqrMagnitude > 0.0001f ? facing.normalized : routeForward;
            float along = Vector3.Dot(velocity, routeForward);
            float face = Vector3.Dot(facing, routeForward);
            bool backwards = (face < -0.35f && speed > 2f && along < -1f) || (bestProgress - progress > 14f && along < -1f);
            wrongTimer = backwards ? Mathf.Min(1.2f, wrongTimer + dt) : Mathf.Max(0f, wrongTimer - dt * 2f);
            if (!wrongWay && wrongTimer > 0.8f)
            {
                wrongWay = true;
                nextWrongFlash = 0f;
                GameAudio.Play(Sfx.Warning, 0.6f);
                DirectionPrompt.Show(wrongWayPrompt, 2.2f);
            }
            else if (wrongWay && wrongTimer < 0.15f)
            {
                wrongWay = false;
            }
            if (wrongWay && Time.time >= nextWrongFlash && manager.Hud)
            {
                nextWrongFlash = Time.time + 1.7f;
                manager.Hud.Flash(wrongWayText, WrongColor, 1.6f);
            }

            flipTimer = kart.transform.up.y < 0.3f ? flipTimer + dt : 0f;
            bool fell = kart.transform.position.y < routePoint.y - fallDepth;
            if (flipTimer > flipRespawnTime || fell)
            {
                flipTimer = 0f;
                tracking = false;
                manager.RespawnAtCheckpoint();
                return;
            }

            bool pushing = kart.Input.Accelerate || kart.Input.Brake;
            stuckTimer = pushing && speed < 0.8f ? stuckTimer + dt : 0f;
            if (stuckTimer > 3f && Time.time >= nextStuckHint)
            {
                nextStuckHint = Time.time + 10f;
                DirectionPrompt.Show(stuckPrompt, 3.5f);
            }
        }

        void LateUpdate()
        {
            var manager = LevelManager.Instance;
            if (!manager || !manager.Kart || length <= 0f) return;
            if (!mapBuilt) BuildMap();
            NextTarget(manager, out float target, out string label, out int kind);
            UpdateGuideArrow(manager, target, label);
            UpdateMap(manager, kind);
        }

        void FindGuide()
        {
            var prompt = FindAnyObjectByType<DirectionPrompt>();
            if (!prompt) return;
            foreach (var rect in prompt.GetComponentsInChildren<RectTransform>(true))
                if (rect.name == "GuideArrow") guideArrow = rect;
            foreach (var text in prompt.GetComponentsInChildren<TextMeshProUGUI>(true))
                if (text.name == "GuideDistance") guideLabel = text;
        }

        void UpdateGuideArrow(LevelManager manager, float target, string label)
        {
            if (!guideArrow || !guideLabel) FindGuide();
            var cam = Camera.main;
            if (!guideArrow || !cam) return;
            var kart = manager.Kart;
            float remaining = target - progress;
            float speed = kart.Rigidbody.linearVelocity.magnitude;
            float reach = lookAhead + speed * 0.35f;
            float aimDistance = remaining > 0f ? progress + Mathf.Min(reach, remaining) : progress - Mathf.Min(reach, -remaining);
            if (wrongWay) aimDistance = progress + reach;
            Vector3 aim = Sample(aimDistance, out _);
            Vector3 to = aim - kart.transform.position;
            to.y = 0f;
            Vector3 fwd = cam.transform.forward;
            fwd.y = 0f;
            if (to.sqrMagnitude < 0.01f || fwd.sqrMagnitude < 0.0001f) return;
            float angle = Vector3.SignedAngle(fwd.normalized, to.normalized, Vector3.up);
            guideArrow.localRotation = Quaternion.Euler(0f, 0f, -angle);
            if (guideLabel) guideLabel.text = wrongWay ? "BUMALIK!" : label + "  " + Mathf.RoundToInt(Mathf.Abs(remaining)) + " m";
        }

        void BuildMap()
        {
            var map = RoadMinimap.Instance;
            if (!map || !track) return;
            mapBuilt = true;
            mapArea = RoadMapRenderer.MapArea(track.points, track.roadHalfWidth);
            var assets = GameAssets.Instance;
            foreach (var rect in map.GetComponentsInChildren<RectTransform>(true))
            {
                if (rect.name != "Content" || !rect.parent || rect.parent.name != "Inner") continue;
                float size = rect.sizeDelta.x;
                float scale = size > RoadMinimap.MiniSize + 1f ? 1.6f : 1f;
                var view = new MapView
                {
                    content = rect,
                    player = rect.Find("Player") as RectTransform,
                    finish = rect.Find("Finish") as RectTransform
                };
                view.halo = NewImage(rect, "Level5PlayerHalo", MapSprites.Ring, Color.white, 60f * scale, out _);
                if (shop)
                {
                    view.shop = NewImage(rect, "Level5ShopMarker", MapSprites.Circle, ShopColor, 30f * scale, out view.shopImage);
                    var outline = view.shop.gameObject.AddComponent<Outline>();
                    outline.effectColor = InkColor;
                    outline.effectDistance = new Vector2(2.5f, -2.5f);
                    var text = new GameObject("Label", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
                    text.transform.SetParent(view.shop, false);
                    if (assets && assets.titleFont) text.font = assets.titleFont;
                    text.text = "H";
                    text.fontSize = 22f * scale;
                    text.fontStyle = FontStyles.Bold;
                    text.alignment = TextAlignmentOptions.Center;
                    text.color = Color.white;
                    text.raycastTarget = false;
                    text.rectTransform.sizeDelta = new Vector2(30f * scale, 30f * scale);
                    Vector2 uv = RoadMapRenderer.ToUv(mapArea, shop.Position);
                    view.shop.anchoredPosition = new Vector2((uv.x - 0.5f) * size, (uv.y - 0.5f) * size);
                }
                views.Add(view);
            }
        }

        static RectTransform NewImage(RectTransform parent, string name, Sprite sprite, Color color, float size, out Image image)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(size, size);
            image = go.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            return rect;
        }

        void UpdateMap(LevelManager manager, int kind)
        {
            if (views.Count == 0) return;
            float t = Time.unscaledTime;
            float pulse = 1.25f + Mathf.Sin(t * 6f) * 0.15f;
            foreach (var view in views)
            {
                if (!view.content) continue;
                Quaternion upright = Quaternion.Inverse(view.content.localRotation);
                float inverse = 1f / Mathf.Max(0.01f, view.content.localScale.x);
                if (view.halo && view.player)
                {
                    view.halo.anchoredPosition = view.player.anchoredPosition;
                    view.halo.localScale = Vector3.one * inverse * (1f + Mathf.Sin(t * 5f) * 0.12f);
                    view.halo.SetAsLastSibling();
                    view.player.SetAsLastSibling();
                }
                if (view.shop)
                {
                    bool next = kind == 1;
                    bool done = CoinWallet.FinalReady;
                    view.shopImage.color = next ? NextColor : done ? DoneColor : ShopColor;
                    view.shop.localRotation = upright;
                    view.shop.localScale = Vector3.one * inverse * (next ? pulse : 1f);
                }
                if (view.finish && kind == 2) view.finish.localScale = Vector3.one * inverse * pulse;
            }
        }
    }
}
