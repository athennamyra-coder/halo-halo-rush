using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HaloHaloRush
{
    public enum CursorIcon
    {
        Normal = 0,
        Hand = 1,
        Talk = 2
    }

    [DefaultExecutionOrder(1000)]
    public class CursorManager : MonoBehaviour
    {
        const string HideKey = "HHR_HideCursorDriving";

        static CursorManager instance;
        static readonly HashSet<object> menus = new HashSet<object>();
        static CursorIcon requestedIcon;
        static int requestFrame = -1;

        Texture2D[] icons;
        CursorIcon appliedIcon = (CursorIcon)(-1);
        CursorLockMode appliedLock = (CursorLockMode)(-1);
        bool appliedVisible;

        public static bool SceneIsMenu { get; set; }

        public static bool HideCursorWhileDriving
        {
            get => PlayerPrefs.GetInt(HideKey, 0) == 1;
            set { PlayerPrefs.SetInt(HideKey, value ? 1 : 0); PlayerPrefs.Save(); }
        }

        public static bool InMenu
        {
            get
            {
                if (SceneIsMenu || menus.Count > 0 || Time.timeScale <= 0f) return true;
                var dialogue = DialogueUI.Instance;
                if (dialogue && dialogue.IsOpen) return true;
                var story = StoryDirector.Instance;
                return story && story.InCutscene;
            }
        }

        public static bool GameplayCursorHidden => !InMenu && HideCursorWhileDriving;

        public static bool MouseLookActive => !InMenu && (HideCursorWhileDriving || Input.GetMouseButton(1));

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            if (instance) return;
            var go = new GameObject("CursorManager");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<CursorManager>();
            SceneManager.sceneLoaded += (scene, mode) =>
            {
                menus.Clear();
                SceneIsMenu = scene.name == LevelCatalog.MainMenuScene;
            };
            SceneIsMenu = SceneManager.GetActiveScene().name == LevelCatalog.MainMenuScene;
        }

        public static void OpenMenu(object owner)
        {
            if (owner != null) menus.Add(owner);
        }

        public static void CloseMenu(object owner)
        {
            if (owner != null) menus.Remove(owner);
        }

        public static void RequestIcon(CursorIcon icon)
        {
            if (requestFrame == Time.frameCount && icon <= requestedIcon) return;
            requestedIcon = icon;
            requestFrame = Time.frameCount;
        }

        void Awake()
        {
            icons = new[] { MakeArrow(), MakeHand(), MakeTalk() };
        }

        void LateUpdate()
        {
            bool menu = InMenu;
            bool hide = !menu && HideCursorWhileDriving;
            CursorLockMode lockMode = hide ? CursorLockMode.Locked : menu ? CursorLockMode.None : CursorLockMode.Confined;
            if (Application.isEditor && !hide) lockMode = CursorLockMode.None;
            bool visible = !hide;
            if (lockMode != appliedLock || visible != appliedVisible || Cursor.lockState != lockMode || Cursor.visible != visible)
            {
                appliedLock = lockMode;
                appliedVisible = visible;
                Cursor.lockState = lockMode;
                Cursor.visible = visible;
            }
            CursorIcon icon = requestFrame == Time.frameCount ? requestedIcon : CursorIcon.Normal;
            if (icon != appliedIcon)
            {
                appliedIcon = icon;
                var texture = icons[(int)icon];
                Vector2 hotspot = icon == CursorIcon.Normal ? new Vector2(3f, 3f) : icon == CursorIcon.Hand ? new Vector2(11f, 2f) : new Vector2(6f, 4f);
                Cursor.SetCursor(texture, hotspot, CursorMode.Auto);
            }
        }

        void OnApplicationFocus(bool focus)
        {
            if (focus)
            {
                appliedLock = (CursorLockMode)(-1);
                appliedIcon = (CursorIcon)(-1);
            }
        }

        const int Size = 32;
        static readonly Color Outline = new Color(0.16f, 0.06f, 0.24f, 1f);
        static readonly Color Pink = new Color(1f, 0.32f, 0.62f, 1f);
        static readonly Color Yellow = new Color(1f, 0.84f, 0.15f, 1f);
        static readonly Color White = Color.white;

        static Texture2D NewTexture(string name)
        {
            var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false) { name = name, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var clear = new Color[Size * Size];
            texture.SetPixels(clear);
            return texture;
        }

        static bool InPolygon(Vector2[] poly, Vector2 p)
        {
            bool inside = false;
            for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
            {
                if ((poly[i].y > p.y) != (poly[j].y > p.y) && p.x < (poly[j].x - poly[i].x) * (p.y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x) inside = !inside;
            }
            return inside;
        }

        static void Fill(Texture2D texture, System.Func<Vector2, bool> inside, Color fill, int outline)
        {
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    var p = new Vector2(x + 0.5f, Size - y - 0.5f);
                    if (inside(p))
                    {
                        texture.SetPixel(x, y, fill);
                        continue;
                    }
                    bool edge = false;
                    for (int dy = -outline; dy <= outline && !edge; dy++)
                        for (int dx = -outline; dx <= outline && !edge; dx++)
                            if (inside(p + new Vector2(dx, dy))) edge = true;
                    if (edge && texture.GetPixel(x, y).a < 0.5f) texture.SetPixel(x, y, Outline);
                }
            }
        }

        static Texture2D MakeArrow()
        {
            var texture = NewTexture("CursorFiesta");
            var poly = new[] { new Vector2(3, 3), new Vector2(3, 24), new Vector2(9, 18), new Vector2(13, 27), new Vector2(17, 25), new Vector2(13, 17), new Vector2(21, 17) };
            Fill(texture, p => InPolygon(poly, p), Pink, 2);
            Fill(texture, p => InPolygon(new[] { new Vector2(5, 7), new Vector2(5, 13), new Vector2(9, 10) }, p), Yellow, 0);
            texture.Apply();
            return texture;
        }

        static Texture2D MakeHand()
        {
            var texture = NewTexture("CursorHand");
            System.Func<Vector2, bool> hand = p =>
            {
                bool finger = p.x >= 9f && p.x <= 14f && p.y >= 2f && p.y <= 16f;
                bool palm = p.x >= 7f && p.x <= 24f && p.y >= 13f && p.y <= 27f;
                bool knuckles = p.x >= 14f && p.x <= 24f && p.y >= 10f && p.y <= 14f;
                bool thumb = p.x >= 3f && p.x <= 8f && p.y >= 15f && p.y <= 21f;
                return finger || palm || knuckles || thumb;
            };
            Fill(texture, hand, Yellow, 2);
            Fill(texture, p => p.x >= 10f && p.x <= 22f && p.y >= 24f && p.y <= 26f, Pink, 0);
            texture.Apply();
            return texture;
        }

        static Texture2D MakeTalk()
        {
            var texture = NewTexture("CursorTalk");
            System.Func<Vector2, bool> bubble = p =>
            {
                Vector2 c = new Vector2(17f, 13f);
                Vector2 d = new Vector2((p.x - c.x) / 12f, (p.y - c.y) / 9f);
                bool body = d.sqrMagnitude <= 1f;
                bool tail = InPolygon(new[] { new Vector2(6, 18), new Vector2(3, 28), new Vector2(13, 20) }, p);
                return body || tail;
            };
            Fill(texture, bubble, White, 2);
            for (int i = 0; i < 3; i++)
            {
                var dot = new Vector2(11f + i * 6f, 13f);
                Fill(texture, p => (p - dot).sqrMagnitude <= 3.2f, Pink, 0);
            }
            texture.Apply();
            return texture;
        }
    }
}
