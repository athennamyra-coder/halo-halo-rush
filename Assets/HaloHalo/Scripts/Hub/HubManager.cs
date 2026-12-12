using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace HaloHaloRush
{
    public class HubManager : MonoBehaviour
    {
        public HubPlayer player;
        public HubCamera hubCamera;
        public Transform spawnPoint;
        public List<LevelEntrance> entrances = new List<LevelEntrance>();
        public LevelEntrance secretEntrance;
        public GameObject riddleSign;
        public Rect mapArea = new Rect(-280f, -30f, 500f, 180f);
        public ShopShelf shopShelf;

        static HubManager instance;

        Transform hudRoot;
        ObjectivePanelUI objectivePanel;
        HUDButtons hudButtons;
        Transform mapRoot;
        bool mapExpanded;
        static readonly Vector2 MapOffset = new Vector2(-2.05f, -1.3f);
        const float MapScale = 0.75f;
        string lastObjective;
        float stuckHintCooldown;
        Text3D toastText;
        Text3D controlsHint;
        Transform infoCard;
        Transform infoPreviewHolder;
        Material infoPreviewMaterial;
        Text3D infoTitle;
        Text3D infoBody;
        Text3D infoLock;
        Transform infoIconHolder;
        Transform[] infoStars = new Transform[3];
        Ingredient? infoIngredient;
        LevelEntrance infoShown;
        Text3D worldPrompt;
        Transform bannerRoot;
        Text3D bannerText;
        GameObject fadeQuad;
        MaterialPropertyBlock fadeBlock;
        Color fadeColor = Color.white;
        float fadeAlpha;
        float toastTime;
        float bannerTime;
        float hintTime = 12f;
        bool paused;
        bool teleporting;
        HubPauseMenu3D pauseMenu;
        LevelEntrance nearest;

        public static HubManager Instance => instance;
        public HubPlayer Player => player;
        public IReadOnlyList<LevelEntrance> Entrances => entrances;
        public LevelEntrance SecretEntrance => secretEntrance;
        public bool NearEntrance => nearest != null;

        void Awake()
        {
            instance = this;
            Time.timeScale = 1f;
            AudioListener.pause = false;
            HubPlayer.Locked = false;
        }

        void OnDestroy()
        {
            if (instance == this) instance = null;
            CursorManager.CloseMenu(this);
        }

        void Start()
        {
            UIRig3D.Ensure(hubCamera ? hubCamera.Camera : Camera.main);
            BuildHud();
            PlacePlayer();
            if (riddleSign) riddleSign.SetActive(HubSave.AllMainWon());
            foreach (var e in entrances) if (e) e.Refresh();
            if (secretEntrance) secretEntrance.Refresh();
            MusicManager.PlayTheme(); // continues the menu theme without restarting it
            gameObject.AddComponent<AmbienceAudio>();
            fadeAlpha = 1f;
            fadeColor = Color.white;
            StartCoroutine(FadeTo(0f, 0.8f));
        }

        void PlacePlayer()
        {
            int ret = HubSave.ReturnLevel;
            Transform target = spawnPoint;
            foreach (var e in entrances)
                if (e && e.kind == EntranceKind.Main && e.levelNumber == ret && e.returnPoint) target = e.returnPoint;
            if (ret == HubSave.SecretLevel && secretEntrance && secretEntrance.returnPoint) target = secretEntrance.returnPoint;
            if (target && player) player.Teleport(target.position, target.rotation);
            if (hubCamera) hubCamera.SnapBehind();
            HubSave.ReturnLevel = 0;
            if (ret > 0)
            {
                bool won = HubSave.LevelWon(ret);
                var info = LevelCatalog.Get(ret);
                Toast(won ? "Tapos ang " + info.Title + "! " + SaveSystem.Stars(ret) + "/3 bituin" : "Subukan ulit ang " + info.Title + " kahit kailan!", won ? FiestaPalette.Green : FiestaPalette.Orange);
                if (won && ret < HubSave.MainLevelCount) Banner("Bukas na ang daan sa Level " + (ret + 1) + "!", FiestaPalette.Yellow);
                if (won && ret == HubSave.MainLevelCount && HubSave.AllMainWon()) Banner("May kumikinang na ginto sa baryo...", new Color(1f, 0.85f, 0.3f));
                if (won && ret == HubSave.SecretLevel) Banner("Kumpleto na ang mga sangkap!", new Color(1f, 0.85f, 0.3f));
            }
        }

        Transform Anchor(string name, Vector2 viewport, Vector2 offset, float scale = 0.7f, float depth = 0f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(hudRoot, false);
            go.transform.localScale = Vector3.one * scale;
            UIAnchor3D.Attach(go, viewport, offset * scale, depth);
            return go.transform;
        }

        void BuildHud()
        {
            var rig = UIRig3D.Instance;
            hudRoot = new GameObject("HubHUD").transform;
            hudRoot.SetParent(rig.transform, false);

            objectivePanel = ObjectivePanelUI.Create(transform);

            var map = Anchor("Minimap", new Vector2(1f, 1f), MapOffset, MapScale);
            mapRoot = map;
            hudButtons = HUDButtons.Create(transform, TogglePause, ToggleMap, SettingsPopup.Open);
            Minimap3D.Create(this, map, mapArea);

            infoCard = Anchor("InfoCard", new Vector2(1f, 0f), new Vector2(-3.25f, 1.7f), 0.7f);
            UIPanels.Panel("Panel", infoCard, new Vector2(6.2f, 2.9f), FiestaPalette.Pink, 0.18f);
            infoTitle = Text3D.Create("Title", infoCard, "", 3.4f, FiestaPalette.Pink, FiestaPalette.Purple, 3, 0.012f, true);
            infoTitle.transform.localPosition = new Vector3(0f, 1.05f, -0.16f);
            infoBody = Text3D.Create("Body", infoCard, "", 1.85f, FiestaPalette.Ink, FiestaPalette.Cream, 1, 0.005f, false, TMPro.TextAlignmentOptions.Left);
            infoBody.SetWrapping(2.75f, 1.75f);
            infoBody.transform.localPosition = new Vector3(-0.35f, 0.05f, -0.16f);
            infoIconHolder = new GameObject("Icon").transform;
            infoIconHolder.SetParent(infoCard, false);
            infoIconHolder.localPosition = new Vector3(-2.45f, 0.2f, -0.35f);
            for (int i = 0; i < 3; i++)
            {
                infoStars[i] = new GameObject("Star" + i).transform;
                infoStars[i].SetParent(infoCard, false);
                infoStars[i].localPosition = new Vector3(-2.9f + i * 0.45f + 0.0f, -0.8f, -0.2f);
            }
            infoLock = Text3D.Create("Lock", infoCard, "", 1.8f, new Color(0.85f, 0.15f, 0.2f), FiestaPalette.Cream, 1, 0.005f, true);
            infoLock.transform.localPosition = new Vector3(-0.35f, -1.05f, -0.2f);
            infoPreviewHolder = new GameObject("Preview").transform;
            infoPreviewHolder.SetParent(infoCard, false);
            infoPreviewHolder.localPosition = new Vector3(2.0f, -0.1f, -0.1f);
            infoCard.gameObject.SetActive(false);

            var toast = Anchor("Toast", new Vector2(0.5f, 0.7f), Vector2.zero, 0.8f);
            toastText = Text3D.Create("Toast", toast, "", 4.5f, FiestaPalette.Yellow, FiestaPalette.Pink, 4, 0.015f, true);
            toastText.gameObject.SetActive(false);

            bannerRoot = Anchor("Banner", new Vector2(0.5f, 0.62f), Vector2.zero, 0.9f, -1.2f);
            UIPanels.Panel("Panel", bannerRoot, new Vector2(8.4f, 1.3f), new Color(1f, 0.82f, 0.25f), 0.2f);
            bannerText = Text3D.Create("Text", bannerRoot, "", 6f, new Color(1f, 0.85f, 0.25f), FiestaPalette.Purple, 5, 0.02f, true);
            bannerText.transform.localPosition = new Vector3(0f, 0f, -0.2f);
            bannerRoot.gameObject.SetActive(false);

            var hint = Anchor("ControlsHint", new Vector2(0.5f, 0f), new Vector2(0f, 0.45f), 0.7f);
            controlsHint = Text3D.Create("Hint", hint, "WASD walk   SHIFT run   SPACE jump x2   C crouch   Mouse look   Scroll zoom   E talk / enter   Hold R reset   ESC pause", 1.8f, Color.white, FiestaPalette.Ink, 2, 0.006f, false);

            var assets = GameAssets.Instance;
            fadeQuad = MeshFactory.CreateMeshObject("Fade", MeshFactory.RoundedSlab(60f, 40f, 0.01f, 0.01f, 1), assets ? assets.fadeMaterial : null, rig.transform);
            fadeQuad.transform.localPosition = new Vector3(0f, 0f, UIRig3D.PlaneDistance - 0.2f);
            fadeBlock = new MaterialPropertyBlock();
            MeshFactory.SetLayerRecursive(hudRoot.gameObject, UIRig3D.Layer);
            fadeQuad.layer = UIRig3D.Layer;

            var promptGo = new GameObject("WorldPrompt");
            worldPrompt = Text3D.Create("Prompt", promptGo.transform, "E / Click: Pumasok", 6f, FiestaPalette.Yellow, FiestaPalette.Purple, 3, 0.03f, true);
            promptGo.SetActive(false);
            RefreshHud();
        }

        void RefreshHud()
        {
            int total = StoryDirector.Instance ? StoryDirector.Instance.TotalItems : 0;
            objectivePanel.SetCounters(StorySave.ItemsFound, total, SaveSystem.TotalStars());
            string objective = StoryObjectives.Objective(StoryObjectives.Current);
            bool changed = lastObjective != null && objective != lastObjective;
            lastObjective = objective;
            objectivePanel.SetObjective(objective, changed);
        }

        public void RefreshStory()
        {
            RefreshHud();
            foreach (var e in entrances) if (e) e.Refresh();
            if (secretEntrance) secretEntrance.Refresh();
        }

        public void SetHudVisible(bool visible)
        {
            if (hudRoot) hudRoot.gameObject.SetActive(visible);
            if (objectivePanel) objectivePanel.SetVisible(visible);
            if (hudButtons) hudButtons.SetVisible(visible);
            if (!visible)
            {
                worldPrompt.transform.parent.gameObject.SetActive(false);
                infoCard.gameObject.SetActive(false);
            }
        }

        void UpdateQuestDistance()
        {
            var story = StoryDirector.Instance;
            if (!story || !player) return;
            var target = story.QuestTarget(out bool known);
            var step = StoryObjectives.Current;
            var view = hubCamera ? hubCamera.transform : Camera.main ? Camera.main.transform : null;
            if (known && target.HasValue)
            {
                Vector3 to = target.Value - player.transform.position;
                to.y = 0f;
                objectivePanel.SetDistance("Layo: " + Mathf.RoundToInt(to.magnitude) + " m", to, view);
            }
            else if (StoryObjectives.HasDirections(step)) objectivePanel.SetDistance("Magtanong sa mga taga-baryo.", null, view);
            else objectivePanel.SetDistance("", null, view);
        }

        public void StuckHint()
        {
            if (stuckHintCooldown > 0f) return;
            stuckHintCooldown = 8f;
            Toast("Naipit? Pindutin nang matagal ang R para bumalik", FiestaPalette.Cyan);
        }

        public void Toast(string message, Color color)
        {
            if (!toastText) return;
            toastText.gameObject.SetActive(true);
            toastText.Text = message;
            toastText.Color = color;
            toastTime = 2.4f;
        }

        public void Banner(string message, Color color)
        {
            if (!bannerText) return;
            bannerRoot.gameObject.SetActive(true);
            bannerText.Text = message;
            bannerText.Color = color;
            bannerTime = 3f;
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            var story = StoryDirector.Instance;
            bool busy = story && story.Busy;
            stuckHintCooldown -= dt;
            if (!teleporting && !busy && !SettingsPopup.BlocksEscape && (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P)))
            {
                if (mapExpanded) ToggleMap();
                else TogglePause();
            }
            if (!paused && !teleporting && !busy && !SettingsPopup.IsOpen && Input.GetKeyDown(KeyCode.M)) ToggleMap();
            UpdateOverlays(dt);
            if (paused || teleporting) return;
            UpdateQuestDistance();
            if (busy)
            {
                worldPrompt.transform.parent.gameObject.SetActive(false);
                return;
            }
            UpdateNearest();
            if (Input.GetKeyDown(KeyCode.E))
            {
                if (story && story.TryTalk()) return;
                if (nearest) TryEnter(nearest, false);
            }
        }

        void UpdateOverlays(float dt)
        {
            if (toastTime > 0f)
            {
                toastTime -= dt;
                toastText.Alpha = Mathf.Clamp01(toastTime / 0.4f);
                if (toastTime <= 0f) toastText.gameObject.SetActive(false);
            }
            if (bannerTime > 0f)
            {
                bannerTime -= dt;
                float t = 3f - bannerTime;
                bannerRoot.localScale = Vector3.one * Mathf.Min(1f, t * 4f) * (1f + Mathf.Sin(Time.unscaledTime * 4f) * 0.02f);
                if (bannerTime <= 0f) bannerRoot.gameObject.SetActive(false);
            }
            if (hintTime > 0f && controlsHint)
            {
                hintTime -= dt;
                controlsHint.Alpha = Mathf.Clamp01(hintTime / 1.5f);
                if (hintTime <= 0f) controlsHint.gameObject.SetActive(false);
            }
            if (fadeQuad)
            {
                fadeQuad.SetActive(fadeAlpha > 0.001f);
                fadeBlock.SetColor("_BaseColor", new Color(fadeColor.r, fadeColor.g, fadeColor.b, fadeAlpha));
                fadeQuad.GetComponent<MeshRenderer>().SetPropertyBlock(fadeBlock);
            }
        }

        void UpdateNearest()
        {
            if (!player) return;
            Vector3 p = player.transform.position;
            LevelEntrance best = null;
            LevelEntrance info = null;
            float bestDistance = float.MaxValue;
            float infoDistance = float.MaxValue;
            foreach (var e in AllEntrances())
            {
                if (!e || !e.IsActive) continue;
                float d = Vector3.Distance(p, e.DoorPosition);
                if (e.IsSecret)
                {
                    if (!HubSave.SecretDiscovered && d < 10f)
                    {
                        HubSave.SecretDiscovered = true;
                        StorySave.DiscoverEntrance(HubSave.SecretLevel);
                        Banner("Natuklasan mo ang lihim na pasukan!", new Color(1f, 0.85f, 0.25f));
                        GameAudio.Play(Sfx.Star, 0.9f);
                        RefreshStory();
                    }
                }
                else if (e.kind == EntranceKind.Main && !StorySave.EntranceDiscovered(e.levelNumber) && d < 14f)
                {
                    StorySave.DiscoverEntrance(e.levelNumber);
                    Banner("Natuklasan mo ang " + LevelCatalog.Get(e.levelNumber).Title + "!", FiestaPalette.Yellow);
                    GameAudio.Play(Sfx.Star, 0.9f);
                    RefreshStory();
                }
                if (d < e.interactRadius && d < bestDistance) { best = e; bestDistance = d; }
                if (d < e.infoRadius && d < infoDistance && !e.IsSecret) { info = e; infoDistance = d; }
                if (e.IsSecret && d < e.interactRadius) { info = e; infoDistance = d; }
            }
            nearest = best;
            ShowInfo(info);
            var promptRoot = worldPrompt.transform.parent;
            promptRoot.gameObject.SetActive(best != null);
            if (best)
            {
                Vector3 anchor = best.promptAnchor ? best.promptAnchor.position : best.DoorPosition + Vector3.up * 2.6f;
                promptRoot.position = anchor + Vector3.up * Mathf.Sin(Time.time * 3f) * 0.08f;
                var cam = hubCamera ? hubCamera.Camera : Camera.main;
                if (cam) promptRoot.rotation = Quaternion.LookRotation(promptRoot.position - cam.transform.position);
                promptRoot.localScale = Vector3.one * 0.12f;
                bool open = best.IsOpen;
                worldPrompt.Text = open ? "E / Click: Pumasok" : "Nakakandado";
                worldPrompt.Color = open ? FiestaPalette.Yellow : new Color(0.9f, 0.3f, 0.3f);
            }
        }

        IEnumerable<LevelEntrance> AllEntrances()
        {
            foreach (var e in entrances) yield return e;
            if (secretEntrance) yield return secretEntrance;
        }

        void ShowInfo(LevelEntrance entrance)
        {
            infoCard.gameObject.SetActive(entrance != null);
            if (!entrance || entrance == infoShown) return;
            infoShown = entrance;
            var level = LevelCatalog.Get(entrance.levelNumber);
            bool open = entrance.IsOpen;
            infoTitle.Text = "Level " + level.Number + ": " + level.Title;
            infoBody.Text = "Sangkap: <b>" + IngredientInfo.Name(level.Ingredient) + "</b> x" + level.Required + "\nOras: <b>" + SaveSystem.FormatTime(level.TimeLimit) + "</b>\n" + (entrance.kind == EntranceKind.Extra ? "Shortcut: " + entrance.landmarkName : entrance.landmarkName) + "\n<size=80%><color=#1E8C3A>Hadlang: babagal ka lang, hindi mawawala ang sangkap.</color></size>";
            foreach (Transform child in infoPreviewHolder) Destroy(child.gameObject);
            if (infoPreviewMaterial) Destroy(infoPreviewMaterial);
            var assetsForPreview = GameAssets.Instance;
            var preview = assetsForPreview ? assetsForPreview.RoadPreview(level.Number) : null;
            if (preview) RulesScreen3D.CreatePreview(infoPreviewHolder, preview, 2.2f, out infoPreviewMaterial);
            infoLock.Text = open ? "" : "Tapusin muna ang naunang level";
            foreach (Transform child in infoIconHolder) Destroy(child.gameObject);
            var icon = HudController3D.CreateIcon(level.Ingredient, infoIconHolder, 0.7f);
            if (!open)
            {
                var assets = GameAssets.Instance;
                var body = MeshFactory.CreateMeshObject("LockBody", MeshFactory.RoundedSlab(0.5f, 0.42f, 0.25f, 0.06f), assets ? assets.lockMaterial : null, infoIconHolder);
                body.transform.localPosition = new Vector3(0f, -0.1f, -0.3f);
                var shackle = MeshFactory.CreateMeshObject("Shackle", MeshFactory.RoundedSlab(0.34f, 0.4f, 0.08f, 0.16f), assets ? assets.lockMaterial : null, infoIconHolder);
                shackle.transform.localPosition = new Vector3(0f, 0.22f, -0.3f);
            }
            int stars = SaveSystem.Stars(level.Number);
            for (int i = 0; i < 3; i++)
            {
                foreach (Transform child in infoStars[i]) Destroy(child.gameObject);
                infoStars[i].gameObject.SetActive(open);
                UIPanels.Star(infoStars[i], i < stars, 0.17f);
            }
            MeshFactory.SetLayerRecursive(infoCard.gameObject, UIRig3D.Layer);
            GameAudio.Play(Sfx.Hover, 0.5f);
        }

        public void TryEnter(LevelEntrance entrance, bool walkedIn)
        {
            if (teleporting || paused || !entrance || !entrance.IsActive) return;
            if (StoryDirector.Instance && StoryDirector.Instance.Busy) return;
            if (!StorySave.TalkedToNena)
            {
                if (!walkedIn || toastTime <= 0f)
                {
                    GameAudio.Play(Sfx.Locked, 0.8f);
                    Toast("Kausapin mo muna si Tita Nena sa Halo-Halo shop!", FiestaPalette.Orange);
                }
                return;
            }
            if (!entrance.IsOpen)
            {
                if (!walkedIn || toastTime <= 0f)
                {
                    GameAudio.Play(Sfx.Locked, 0.8f);
                    Toast("Tapusin muna ang naunang level", new Color(0.95f, 0.35f, 0.35f));
                }
                return;
            }
            StartCoroutine(TeleportRoutine(entrance));
        }

        IEnumerator TeleportRoutine(LevelEntrance entrance)
        {
            teleporting = true;
            HubPlayer.Locked = true;
            nearest = null;
            worldPrompt.transform.parent.gameObject.SetActive(false);
            infoCard.gameObject.SetActive(false);
            var level = LevelCatalog.Get(entrance.levelNumber);
            HubSave.ReturnLevel = entrance.levelNumber;
            if (entrance.IsSecret)
            {
                fadeColor = new Color(1f, 0.92f, 0.6f);
                Banner("SECRET LEVEL UNLOCKED", new Color(1f, 0.85f, 0.25f));
                for (int i = 0; i < 6; i++)
                {
                    Vector3 burst = entrance.DoorPosition + Vector3.up * (3f + Random.value * 4f) + Random.insideUnitSphere * 4f;
                    ParticleFactory.PickupBurst(burst, i % 2 == 0 ? new Color(1f, 0.82f, 0.25f) : Color.white);
                    GameAudio.Play(Sfx.Firework, 0.8f, Random.Range(0.9f, 1.15f));
                    yield return new WaitForSeconds(0.28f);
                }
                GameAudio.Play(Sfx.Teleport, 1f, 0.85f);
                yield return FadeTo(1f, 1.6f);
            }
            else
            {
                fadeColor = Color.white;
                GameAudio.Play(Sfx.Teleport, 0.9f);
                yield return FadeTo(1f, 0.55f);
            }
            hudRoot.gameObject.SetActive(false);
            if (!HubSave.SkipRules)
            {
                CursorManager.OpenMenu(this);
                bool go = false;
                var assets = GameAssets.Instance;
                RulesScreen3D.Show("Level " + level.Number + ": " + level.Title + "  -  kunin ang " + level.Required + " " + IngredientInfo.Name(level.Ingredient), true, "Tara na!", () => go = true, null, assets ? assets.RoadPreview(level.Number) : null);
                while (!go) yield return null;
            }
            SaveSystem.SelectedLevel = level.Number;
            HubPlayer.Locked = false;
            SceneLoader.Load(level.SceneName);
        }

        IEnumerator FadeTo(float target, float duration)
        {
            float start = fadeAlpha;
            float t = 0f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                fadeAlpha = Mathf.Lerp(start, target, Mathf.SmoothStep(0f, 1f, t / duration));
                yield return null;
            }
            fadeAlpha = target;
        }

        public void ToggleMap()
        {
            if (!mapRoot) return;
            mapExpanded = !mapExpanded;
            var anchor = mapRoot.GetComponent<UIAnchor3D>();
            float scale = mapExpanded ? 1.7f : MapScale;
            if (anchor)
            {
                anchor.viewport = mapExpanded ? new Vector2(0.5f, 0.5f) : new Vector2(1f, 1f);
                anchor.offset = mapExpanded ? Vector2.zero : MapOffset * MapScale;
            }
            mapRoot.localScale = Vector3.one * scale;
            GameAudio.Play(mapExpanded ? Sfx.Whoosh : Sfx.Hover, 0.5f, 1.2f);
        }

        public void TogglePause()
        {
            if (teleporting || SettingsPopup.IsOpen) return;
            if (mapExpanded) ToggleMap();
            paused = !paused;
            HubPlayer.Locked = paused;
            Time.timeScale = paused ? 0f : 1f;
            MusicManager.PauseMusic(paused);
            if (paused) CursorManager.OpenMenu(this);
            else CursorManager.CloseMenu(this);
            if (paused)
            {
                pauseMenu = HubPauseMenu3D.Create(this);
                hudRoot.gameObject.SetActive(false);
                if (hudButtons) hudButtons.SetVisible(false);
                GameAudio.Play(Sfx.Whoosh, 0.5f);
            }
            else
            {
                foreach (var rules in FindObjectsByType<RulesScreen3D>(FindObjectsSortMode.None)) Destroy(rules.gameObject);
                if (pauseMenu) Destroy(pauseMenu.gameObject);
                hudRoot.gameObject.SetActive(true);
                if (hudButtons) hudButtons.SetVisible(true);
            }
        }

        public void GoToMainMenu()
        {
            Time.timeScale = 1f;
            MusicManager.PauseMusic(false);
            HubPlayer.Locked = false;
            SceneLoader.Load(LevelCatalog.MainMenuScene);
        }
    }
}
