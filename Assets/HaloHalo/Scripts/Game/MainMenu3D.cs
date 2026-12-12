using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HaloHaloRush
{
    public class MainMenu3D : MonoBehaviour
    {
        public const string StartHint = "Pindutin ang START para magsimula";
        const string RulesLine = "Welcome to the barangay! Walk to a glowing doorway to start a level.";

        public Camera menuCamera;
        public Transform orbitCenter;
        public MenuOverlay overlay;
        public float orbitRadius = 6.8f;
        public float orbitHeight = 2.2f;
        public float lookHeight = 0.62f;
        public float orbitSpeed = 6f;
        public float zoomRadius = 2.6f;
        public float zoomHeight = 1.45f;
        public float zoomFov = 34f;

        UIRig3D rig;
        MenuNavigator3D navigator;
        Transform titleRoot;
        Transform page;
        float pageAppear;
        float pageOffset;
        float orbitAngle = 200f;
        float zoom;
        float baseFov = 50f;
        bool confirmingReset;
        bool starting;

        void Start()
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
            HaloKartInput.Locked = false;
            CursorManager.SceneIsMenu = true;
            rig = UIRig3D.Ensure(menuCamera ? menuCamera : Camera.main);
            if (menuCamera) baseFov = menuCamera.fieldOfView;
            overlay = MenuOverlay.Ensure(rig, StartHint);
            overlay.FadeAlpha = 0f;
            navigator = gameObject.AddComponent<MenuNavigator3D>();
            navigator.escapeGoesBack = true;
            BuildTitle();
            // The theme starts here and keeps playing into the hub and levels (MusicManager never restarts it).
            MusicManager.PlayTheme();
            ShowMain();
        }

        void BuildTitle()
        {
            titleRoot = rig.CreateRoot("Title");
            var anchor = UIAnchor3D.Attach(titleRoot.gameObject, new Vector2(0.5f, 1f), new Vector2(0f, -0.78f));
            anchor.tiltTowardCamera = false;
            UIPanels.Bunting(titleRoot, 9.5f, 0.66f);
            var title = Text3D.Create("Halo", titleRoot, "<color=#FF4FA0>Halo</color><color=#FFD61F>-</color><color=#8E4DE6>Halo</color> <color=#34CC5C>Rush</color><color=#FFD61F>:</color>", 10.5f, Color.white, FiestaPalette.Ink, 7, 0.03f, true);
            title.transform.localPosition = new Vector3(0f, 0.05f, 0f);
            var subtitle = Text3D.Create("FiestaRun", titleRoot, "Fiesta Run", 6.2f, FiestaPalette.Yellow, FiestaPalette.Pink, 5, 0.025f, true);
            subtitle.transform.localPosition = new Vector3(0f, -0.68f, -0.05f);
            MeshFactory.SetLayerRecursive(titleRoot.gameObject, UIRig3D.Layer);
        }

        Transform NewPage(string name, float offset)
        {
            if (page) Destroy(page.gameObject);
            page = rig.CreateRoot(name);
            pageAppear = 0f;
            pageOffset = offset;
            confirmingReset = false;
            return page;
        }

        void Finish(List<Button3D> buttons, int defaultIndex = 0)
        {
            MeshFactory.SetLayerRecursive(page.gameObject, UIRig3D.Layer);
            navigator.SetButtons(buttons, defaultIndex);
            navigator.InputEnabled = true;
        }

        void ShowMain()
        {
            var root = NewPage("TitlePage", 0f);
            if (titleRoot) titleRoot.gameObject.SetActive(true);
            var buttons = new List<Button3D>();
            float bottom = -rig.HalfHeight;

            var startSize = new Vector2(4.5f, 0.8f);
            var start = Button3D.Create("Start", root, "PRESS HERE TO START", startSize, StartButtonFx.RacingRed, 4.4f);
            start.transform.localPosition = new Vector3(0f, bottom + 1.62f, 0f);
            StartButtonFx.Decorate(start, startSize);
            start.OnClick = StartGame;
            buttons.Add(start);

            string[] labels = { "Levels", "Garage", "Rules", "History", "Settings", "Credits", "Quit" };
            Color[] colors = { FiestaPalette.Pink, FiestaPalette.Cyan, FiestaPalette.Purple, FiestaPalette.Green, FiestaPalette.Cyan, FiestaPalette.Yellow, FiestaPalette.Orange };
            Action[] actions = { ShowLevels, ShowGarage, ShowRules, ShowHistory, ShowSettings, ShowCredits, Quit };
            float spacing = 1.24f;
            for (int i = 0; i < labels.Length; i++)
            {
                var button = Button3D.Create(labels[i], root, labels[i], new Vector2(1.14f, 0.44f), colors[i], 2.5f);
                button.transform.localPosition = new Vector3((i - (labels.Length - 1) * 0.5f) * spacing, bottom + 0.7f, 0f);
                button.OnClick = actions[i];
                buttons.Add(button);
            }

            navigator.OnBack = null;
            overlay.ShowHint(true);
            Finish(buttons, 0);
        }

        void ShowLevels()
        {
            navigator.InputEnabled = false;
            LevelSelectPopup.Open(() => navigator.InputEnabled = true);
        }

        void ShowGarage()
        {
            navigator.InputEnabled = false;
            GaragePopup.Open(() => navigator.InputEnabled = true);
        }

        void ShowCredits()
        {
            navigator.InputEnabled = false;
            CreditsPopup.Open(() => navigator.InputEnabled = true);
        }

        void StartGame()
        {
            if (starting) return;
            starting = true;
            navigator.InputEnabled = false;
            StopAllCoroutines();
            GameAudio.Play(Sfx.EngineRev, 0.9f);
            GameAudio.Play(Sfx.Whoosh, 0.8f, 0.85f);
            StartCoroutine(StartSequence());
        }

        IEnumerator StartSequence()
        {
            overlay.ShowHint(false);
            float duration = 0.9f;
            float t = 0f;
            while (t < duration)
            {
                t += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
                float k = Mathf.Clamp01(t / duration);
                zoom = k;
                overlay.FadeAlpha = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.4f, 1f, k));
                yield return null;
            }
            zoom = 1f;
            overlay.FadeAlpha = 1f;
            if (HubSave.SkipRules || !Application.CanStreamedLevelBeLoaded(LevelCatalog.HubScene))
            {
                LoadGame();
                yield break;
            }
            if (page) page.gameObject.SetActive(false);
            if (titleRoot) titleRoot.gameObject.SetActive(false);
            RulesScreen3D.Show(RulesLine, true, "Tara na!", () => StartCoroutine(FadeAndLoad()), ReturnToTitle);
            yield return overlay.FadeTo(0f, 0.35f);
        }

        IEnumerator FadeAndLoad()
        {
            GameAudio.Play(Sfx.Whoosh, 0.7f);
            yield return overlay.FadeTo(1f, 0.35f);
            LoadGame();
        }

        void LoadGame()
        {
            if (Application.CanStreamedLevelBeLoaded(LevelCatalog.HubScene))
            {
                SceneLoader.Load(LevelCatalog.HubScene);
                return;
            }
            int next = SceneManager.GetActiveScene().buildIndex + 1;
            if (next < SceneManager.sceneCountInBuildSettings) SceneManager.LoadScene(next);
            else SceneLoader.Load(LevelCatalog.Get(1).SceneName);
        }

        void ReturnToTitle()
        {
            StopAllCoroutines();
            StartCoroutine(ReturnSequence());
        }

        IEnumerator ReturnSequence()
        {
            starting = false;
            ShowMain();
            float from = zoom;
            float fadeFrom = overlay.FadeAlpha;
            float t = 0f;
            while (t < 0.5f)
            {
                t += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
                float k = Mathf.SmoothStep(0f, 1f, t / 0.5f);
                zoom = Mathf.Lerp(from, 0f, k);
                overlay.FadeAlpha = Mathf.Lerp(fadeFrom, 0f, k);
                yield return null;
            }
            zoom = 0f;
            overlay.FadeAlpha = 0f;
        }

        void ShowRules()
        {
            if (page) page.gameObject.SetActive(false);
            if (titleRoot) titleRoot.gameObject.SetActive(false);
            navigator.InputEnabled = false;
            overlay.ShowHint(false);
            RulesScreen3D.Show(RulesLine, false, "Back", ReturnToTitle, ReturnToTitle);
        }

        void ShowHistory()
        {
            var root = NewPage("HistoryPage", -0.35f);
            overlay.ShowHint(false);
            var buttons = new List<Button3D>();
            UIPanels.Panel("Panel", root, new Vector2(8.2f, 3.0f), FiestaPalette.Green, 0.16f).localPosition = new Vector3(0f, -0.75f, 0.2f);
            var heading = Text3D.Create("Heading", root, "Run History", 5.5f, FiestaPalette.Yellow, FiestaPalette.Green, 4, 0.02f, true);
            heading.transform.localPosition = new Vector3(0f, 0.45f, -0.1f);

            var runs = SaveSystem.History();
            if (runs.Count == 0)
            {
                var empty = Text3D.Create("Empty", root, "No runs yet. The fiesta is waiting!", 2.6f, FiestaPalette.Ink, FiestaPalette.Cream, 1, 0.006f, false);
                empty.transform.localPosition = new Vector3(0f, -0.5f, -0.1f);
            }
            int rows = Mathf.Min(runs.Count, 6);
            for (int i = 0; i < rows; i++)
            {
                var run = runs[i];
                var info = LevelCatalog.Get(run.level);
                string result = run.won ? "<color=#1E8C3A>WIN " + run.stars + "/3</color>" : "<color=#D23A2A>LOSE</color>";
                string text = run.date + "   L" + run.level + " " + info.Title + "   " + result + "   " + IngredientInfo.Name(info.Ingredient) + " " + run.collected + "/" + run.required + "   " + SaveSystem.FormatTime(run.timeUsed);
                var row = Text3D.Create("Run" + i, root, text, 1.6f, FiestaPalette.Ink, FiestaPalette.Cream, 1, 0.004f, false, TMPro.TextAlignmentOptions.Left);
                row.SetWidth(7.6f);
                row.transform.localPosition = new Vector3(0f, -0.08f - i * 0.36f, -0.12f);
            }

            var back = Button3D.Create("Back", root, "Back", new Vector2(2.2f, 0.58f), FiestaPalette.Orange, 3.8f);
            back.transform.localPosition = new Vector3(-1.3f, -2.3f, 0f);
            back.OnClick = ShowMain;
            buttons.Add(back);

            var reset = Button3D.Create("Reset", root, "Reset Save", new Vector2(2.2f, 0.58f), FiestaPalette.Purple, 3.8f);
            reset.transform.localPosition = new Vector3(1.3f, -2.3f, 0f);
            reset.OnClick = () =>
            {
                if (!confirmingReset)
                {
                    confirmingReset = true;
                    reset.Label.Text = "Sure? Click";
                    return;
                }
                SaveSystem.ResetProgress();
                ShowHistory();
            };
            buttons.Add(reset);
            navigator.OnBack = ShowMain;
            Finish(buttons);
        }

        void ShowSettings()
        {
            var root = NewPage("SettingsPage", 0f);
            if (titleRoot) titleRoot.gameObject.SetActive(false);
            overlay.ShowHint(false);
            var buttons = new List<Button3D>();
            UIPanels.Panel("Panel", root, new Vector2(7.6f, 4.3f), FiestaPalette.Cyan, 0.16f).localPosition = new Vector3(0f, 0f, 0.2f);
            var heading = Text3D.Create("Heading", root, "Settings", 5.5f, FiestaPalette.Yellow, FiestaPalette.Cyan, 4, 0.02f, true);
            heading.transform.localPosition = new Vector3(0f, 2.3f, -0.1f);

            AddVolumeRow(root, buttons, "Music", 1.6f, () => GameAudio.MusicLevel, v => GameAudio.MusicLevel = v);
            AddVolumeRow(root, buttons, "Sounds", 1.02f, () => GameAudio.SfxLevel, v => GameAudio.SfxLevel = v);

            bool fullScreen = Screen.fullScreen;
            AddToggleRow(root, buttons, "Screen", 0.44f, () => ScreenLabel(fullScreen), () =>
            {
                fullScreen = !fullScreen;
                Screen.fullScreen = fullScreen;
            });
            AddToggleRow(root, buttons, "Map turns", -0.14f, () => MapSettings.RotateMinimap ? "On" : "Off", () => MapSettings.RotateMinimap = !MapSettings.RotateMinimap);
            AddToggleRow(root, buttons, "Map pause", -0.72f, () => MapSettings.PauseOnFullMap ? "Pause game" : "Keep racing", () => MapSettings.PauseOnFullMap = !MapSettings.PauseOnFullMap);
            AddToggleRow(root, buttons, "Cursor", -1.3f, () => CursorManager.HideCursorWhileDriving ? "Hide driving" : "Always show", () => CursorManager.HideCursorWhileDriving = !CursorManager.HideCursorWhileDriving);

            var back = Button3D.Create("Back", root, "Back", new Vector2(2.2f, 0.58f), FiestaPalette.Orange, 3.8f);
            back.transform.localPosition = new Vector3(0f, -2.05f, 0f);
            back.OnClick = ShowMain;
            buttons.Add(back);
            navigator.OnBack = ShowMain;
            Finish(buttons, buttons.Count - 1);
        }

        void AddToggleRow(Transform root, List<Button3D> buttons, string name, float y, Func<string> label, Action toggle)
        {
            var text = Text3D.Create(name + "Label", root, name, 2.6f, FiestaPalette.Ink, FiestaPalette.Cream, 1, 0.006f, true, TMPro.TextAlignmentOptions.Left);
            text.SetWidth(2.6f);
            text.transform.localPosition = new Vector3(-1.9f, y, -0.12f);
            var button = Button3D.Create(name.Replace(" ", ""), root, label(), new Vector2(2.6f, 0.5f), FiestaPalette.Purple, 3f);
            button.transform.localPosition = new Vector3(1.2f, y, 0f);
            button.OnClick = () =>
            {
                toggle();
                button.Label.Text = label();
            };
            buttons.Add(button);
        }

        static string ScreenLabel(bool fullScreen) => fullScreen ? "Fullscreen" : "Windowed";

        void AddVolumeRow(Transform root, List<Button3D> buttons, string name, float y, Func<float> get, Action<float> set)
        {
            var label = Text3D.Create(name + "Label", root, name, 2.6f, FiestaPalette.Ink, FiestaPalette.Cream, 1, 0.006f, true, TMPro.TextAlignmentOptions.Left);
            label.SetWidth(2.4f);
            label.transform.localPosition = new Vector3(-1.9f, y, -0.12f);
            var value = Text3D.Create(name + "Value", root, Percent(get()), 2.6f, FiestaPalette.Purple, FiestaPalette.Cream, 1, 0.006f, true);
            value.transform.localPosition = new Vector3(1.2f, y, -0.12f);
            var minus = Button3D.Create(name + "Down", root, "-", new Vector2(0.62f, 0.5f), FiestaPalette.Pink, 4f);
            minus.transform.localPosition = new Vector3(0.2f, y, 0f);
            var plus = Button3D.Create(name + "Up", root, "+", new Vector2(0.62f, 0.5f), FiestaPalette.Green, 4f);
            plus.transform.localPosition = new Vector3(2.2f, y, 0f);
            minus.OnClick = () =>
            {
                set(Mathf.Round((get() - 0.1f) * 10f) / 10f);
                value.Text = Percent(get());
            };
            plus.OnClick = () =>
            {
                set(Mathf.Round((get() + 0.1f) * 10f) / 10f);
                value.Text = Percent(get());
            };
            buttons.Add(minus);
            buttons.Add(plus);
        }

        static string Percent(float value) => Mathf.RoundToInt(value * 100f) + "%";

        void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (page)
            {
                pageAppear = Mathf.MoveTowards(pageAppear, 1f, dt * 3f);
                float eased = 1f - Mathf.Pow(1f - pageAppear, 3f);
                page.localPosition = new Vector3(0f, pageOffset + Mathf.Lerp(-0.25f, 0f, eased), UIRig3D.PlaneDistance);
                page.localRotation = Quaternion.Euler(Mathf.Lerp(35f, 0f, eased), 0f, 0f);
                page.localScale = Vector3.one * Mathf.Lerp(0.85f, 1f, eased) * (1f - zoom * 0.25f);
            }
            if (titleRoot)
            {
                float t = Time.unscaledTime;
                titleRoot.localRotation = Quaternion.Euler(Mathf.Sin(t * 0.9f) * 3f, Mathf.Sin(t * 0.6f) * 6f, Mathf.Sin(t * 1.1f) * 1.5f);
            }
            if (menuCamera && orbitCenter)
            {
                float ease = Mathf.SmoothStep(0f, 1f, zoom);
                orbitAngle += orbitSpeed * dt * (1f - ease);
                float radius = Mathf.Lerp(orbitRadius, zoomRadius, ease);
                float height = Mathf.Lerp(orbitHeight, zoomHeight, ease);
                Vector3 offset = Quaternion.Euler(0f, orbitAngle, 0f) * new Vector3(0f, 0f, -radius);
                menuCamera.transform.position = orbitCenter.position + offset + Vector3.up * height;
                menuCamera.transform.LookAt(orbitCenter.position + Vector3.up * Mathf.Lerp(lookHeight, 0.95f, ease));
                menuCamera.fieldOfView = Mathf.Lerp(baseFov, zoomFov, ease);
            }
        }
    }
}
