using System.Collections;
using System.Collections.Generic;
using KartGame.KartSystems;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HaloHaloRush
{
    public enum RaceState
    {
        Intro,
        Countdown,
        Racing,
        Finished
    }

    public class LevelManager : MonoBehaviour
    {
        public int levelNumber = 1;
        public ArcadeKart kart;
        public ChaseCamera chaseCamera;
        public TrackPath track;
        public Transform startPoint;
        public List<Checkpoint> checkpoints = new List<Checkpoint>();
        public Transform pickupRoot;
        public Transform confettiAnchor;

        static LevelManager instance;

        LevelInfo level;
        HudController3D hud;
        PauseMenu3D pause;
        RoadMinimap minimap;
        HUDButtons hudButtons;
        HaloHaloProgressUI progress;
        RaceState state = RaceState.Intro;
        float timeLeft;
        float elapsed;
        int collected;
        int coins;
        int coinTotal;
        CoinHUD coinHud;
        int nextCheckpoint;
        Checkpoint lastCheckpoint;
        float lastWarning = -10f;
        int lastBeepSecond = -1;
        bool paused;
        bool completeAnnounced;

        public static LevelManager Instance => instance;
        public LevelInfo Level => level;
        public HudController3D Hud => hud;
        public ArcadeKart Kart => kart;
        public RaceState State => state;
        public bool CanCollect => state == RaceState.Racing;
        public int NextCheckpoint => nextCheckpoint;
        public IReadOnlyList<Checkpoint> Checkpoints => checkpoints;
        public bool Paused => paused;
        public bool Talking => PhoneMessageUI.Blocking || FinalShopPurchase.IsOpen;
        public int Coins => coins;
        public int CoinTotal => coinTotal;
        public bool AllCoins => coinTotal > 0 && coins >= coinTotal;
        public float TimeLeft => timeLeft;
        public int Collected => collected;
        public float Elapsed => elapsed;
        public bool HasNextLevel => level != null && level.Number < LevelCatalog.Levels.Length;
        public bool IsFinalLevel => level != null && level.Number == LevelCatalog.Levels.Length;

        public Vector3? GuideTarget
        {
            get
            {
                if (IsFinalLevel && !CoinWallet.FinalReady && FinalShopPurchase.Instance) return FinalShopPurchase.Instance.Position;
                if (nextCheckpoint < checkpoints.Count && checkpoints[nextCheckpoint]) return checkpoints[nextCheckpoint].transform.position;
                var finish = FindAnyObjectByType<FinishLine>();
                if (finish) return finish.transform.position;
                return null;
            }
        }

        void Awake()
        {
            instance = this;
            level = LevelCatalog.Get(levelNumber);
            Time.timeScale = 1f;
            AudioListener.pause = false;
            HaloKartInput.Locked = false;
        }

        void OnDestroy()
        {
            if (instance == this) instance = null;
            Time.timeScale = 1f;
            AudioListener.pause = false;
        }

        void Start()
        {
            var mainCamera = chaseCamera ? chaseCamera.Camera : Camera.main;
            UIRig3D.Ensure(mainCamera);
            hud = HudController3D.Create(level);
            pause = PauseMenu3D.Create(this);
            minimap = RoadMinimap.Create(this);
            // Phone button opens the kart-paired phone (or the old message window in legacy mode).
            hudButtons = HUDButtons.Create(transform, TogglePause, ToggleFullMap, SettingsPopup.Open, MessageService.TogglePhone);
            progress = HaloHaloProgressUI.Create(transform);
            coinHud = CoinHUD.Create(transform);
            // New level: reset the phone's message history and unread badge (music keeps playing).
            if (PhoneSystem.Instance) PhoneSystem.BeginLevel(this);
            else PhoneMessageUI.Ensure();
            DirectionPrompt.Ensure();
            coinTotal = CoinCollectible.TotalValue(true);
            timeLeft = level.TimeLimit;
            checkpoints.Sort((a, b) => a.index.CompareTo(b.index));
            hud.SetIngredients(0, level.Required);
            hud.SetTime(timeLeft, false);
            hud.SetCheckpoints(0, checkpoints.Count);
            if (kart)
            {
                GaragePaint.Apply(kart.gameObject);
                kart.SetCanMove(false);
                kart.Rigidbody.interpolation = RigidbodyInterpolation.Interpolate;
                kart.Rigidbody.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            }
            // One theme for every level (it keeps playing from the menu; a restart does not cut it).
            // The old per-level songs (Karting Music.mp3, Level 2's synthesized beach song) are no longer played.
            MusicManager.PlayTheme();
            StartCoroutine(CountdownRoutine());
        }

        IEnumerator CountdownRoutine()
        {
            state = RaceState.Intro;
            if (chaseCamera) chaseCamera.PlayIntro();
            // Start messages arrive as phone banners; the countdown waits for them (Enter/Space/click skips).
            yield return MessageService.PlayLevelStart();
            if (level.Number == 1) CoinTutorial();
            if (!string.IsNullOrEmpty(level.IntroCard))
            {
                hud.Flash(level.IntroCard, FiestaPalette.Yellow, 3f);
                yield return SkippableWait(2.6f);
            }
            else
            {
                hud.Flash("Level " + level.Number + ": " + level.Title, FiestaPalette.Yellow, 2.2f);
                yield return SkippableWait(1.6f);
                hud.Flash("Collect " + level.Required + " " + IngredientInfo.Name(level.Ingredient) + "!", IngredientInfo.Color(level.Ingredient), 1.6f);
                yield return SkippableWait(1.2f);
            }
            state = RaceState.Countdown;
            for (int i = 3; i > 0; i--)
            {
                hud.ShowCountdown(i.ToString(), i == 3 ? FiestaPalette.Pink : i == 2 ? FiestaPalette.Yellow : FiestaPalette.Green);
                GameAudio.Play(Sfx.CountdownBeep, 0.9f);
                yield return new WaitForSeconds(1f);
            }
            hud.ShowCountdown("GO!", FiestaPalette.Cyan);
            GameAudio.Play(Sfx.Go, 1f);
            state = RaceState.Racing;
            if (kart) kart.SetCanMove(true);
        }

        // The Msg_L1_Coins text is sent with the other Level 1 start messages; this only adds the arrow and prompt.
        void CoinTutorial()
        {
            CoinCollectible first = null;
            float best = float.MaxValue;
            foreach (var c in CoinCollectible.All)
            {
                if (!c || !track) continue;
                float d = track.ClosestDistance(c.transform.position, out _);
                if (d < best && d > 3f)
                {
                    best = d;
                    first = c;
                }
            }
            if (first) first.ShowTutorialArrow(true);
            DirectionPrompt.Show("Collect coins (" + CoinWallet.Symbol + ") to buy yelo and gatas for the final Halo-Halo!", 6f);
        }

        public void GoHome()
        {
            HubSave.PlayEnding = true;
            Time.timeScale = 1f;
            AudioListener.pause = false;
            HaloKartInput.Locked = false;
            LoadingScreen.Load(LevelCatalog.HubScene, "Pauwi na sa barangay...", "Heading home to the barangay...");
        }

        public void GoToNextLevel()
        {
            if (!HasNextLevel) return;
            var next = LevelCatalog.Get(level.Number + 1);
            if (!SaveSystem.IsUnlocked(next.Number)) return;
            Time.timeScale = 1f;
            AudioListener.pause = false;
            HaloKartInput.Locked = false;
            LoadingScreen.LoadLevel(next);
        }

        IEnumerator SkippableWait(float seconds)
        {
            float t = 0f;
            yield return null;
            while (t < seconds)
            {
                t += Time.deltaTime;
                bool click = Input.GetMouseButtonDown(0) && !WorldPointer.OverUI;
                if (click || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.JoystickButton0)) yield break;
                yield return null;
            }
        }

        void ToggleFullMap()
        {
            if (!minimap || paused || state == RaceState.Finished) return;
            if (minimap.FullOpen) minimap.CloseFull();
            else minimap.OpenFull();
        }

        void Update()
        {
            if (Talking || MessageHistory.BlocksEscape) return;
            if (Input.GetKeyDown(KeyCode.Tab) && state != RaceState.Finished && !paused && !SettingsPopup.IsOpen) MessageService.OpenHistory();
            // Esc that just closed the phone must not also pause; P belongs to the phone unless legacy popups are on.
            bool escapeFree = !SettingsPopup.BlocksEscape && !PhoneSystem.BlocksEscape;
            bool pKeyPauses = !PhoneSystem.Instance || PhoneSystem.LegacyPopups;
            if (escapeFree && Input.GetKeyDown(KeyCode.Escape) && minimap && minimap.FullOpen)
            {
                minimap.CloseFull();
            }
            else if (escapeFree && (Input.GetKeyDown(KeyCode.Escape) || (pKeyPauses && Input.GetKeyDown(KeyCode.P)) || Input.GetKeyDown(KeyCode.JoystickButton7)))
            {
                if (state != RaceState.Finished) TogglePause();
            }
            if (paused) return;

            if (kart && hud) hud.SetSpeed(kart.Rigidbody.linearVelocity.magnitude);

            if (state != RaceState.Racing) return;

            timeLeft -= Time.deltaTime;
            elapsed += Time.deltaTime;
            MessageService.TickRaceTime(elapsed);
            bool warning = timeLeft <= 15f;
            hud.SetTime(timeLeft, warning);
            if (warning)
            {
                int second = Mathf.CeilToInt(timeLeft);
                if (second != lastBeepSecond && second <= 10 && second > 0)
                {
                    lastBeepSecond = second;
                    GameAudio.Play(Sfx.Warning, 0.5f);
                    hud.PulseTimer();
                }
            }
            if (timeLeft <= 0f)
            {
                timeLeft = 0f;
                hud.SetTime(0f, true);
                Lose("Time's up! The fiesta needs " + level.Required + " " + IngredientInfo.Name(level.Ingredient) + " and you had " + collected + ".");
                return;
            }

            if (Input.GetKeyDown(KeyCode.R) || Input.GetKeyDown(KeyCode.JoystickButton3)) RespawnAtCheckpoint();
        }

        public void HandleCheckpoint(Checkpoint checkpoint)
        {
            if (state != RaceState.Racing) return;
            if (checkpoint.index == nextCheckpoint)
            {
                checkpoint.MarkPassed(FiestaPalette.Green);
                lastCheckpoint = checkpoint;
                nextCheckpoint++;
                hud.SetCheckpoints(nextCheckpoint, checkpoints.Count);
                GameAudio.Play(Sfx.Checkpoint, 0.8f);
                string message = nextCheckpoint >= checkpoints.Count ? "All checkpoints! To the finish!" : "Checkpoint " + nextCheckpoint + "/" + checkpoints.Count;
                hud.Flash(message, FiestaPalette.Green, 1.2f);
                MessageService.SendTrigger(MessageTriggerType.Checkpoint, nextCheckpoint);
            }
            else if (checkpoint.index > nextCheckpoint && Time.time - lastWarning > 2.5f)
            {
                lastWarning = Time.time;
                GameAudio.Play(Sfx.Warning, 0.6f);
                hud.Flash("Missed checkpoint " + (nextCheckpoint + 1) + "!", FiestaPalette.Orange, 1.6f);
            }
        }

        public void HandleFinishLine()
        {
            if (state != RaceState.Racing) return;
            if (nextCheckpoint < checkpoints.Count)
            {
                if (nextCheckpoint > 0 && Time.time - lastWarning > 2.5f)
                {
                    lastWarning = Time.time;
                    GameAudio.Play(Sfx.Warning, 0.6f);
                    hud.Flash("Dumaan muna sa lahat ng checkpoint!", FiestaPalette.Orange, 1.8f);
                }
                return;
            }
            if (IsFinalLevel && !CoinWallet.FinalReady)
            {
                if (Time.time - lastWarning > 2.5f)
                {
                    lastWarning = Time.time;
                    GameAudio.Play(Sfx.Warning, 0.6f);
                    hud.Flash("Dumaan ka muna sa Halo-Halo shop!", FiestaPalette.Orange, 1.8f);
                    DirectionPrompt.Show("Bumili muna ng yelo at gatas sa Halo-Halo shop!", 4f);
                }
                return;
            }
            if (collected >= level.Required) Win();
            else
            {
                int missing = level.Required - collected;
                Lose("You crossed the finish line missing " + missing + " " + IngredientInfo.Name(level.Ingredient) + " (" + collected + "/" + level.Required + ").");
            }
        }

        public void HandleIngredientCollected(IngredientPickup pickup)
        {
            collected++;
            hud.SetIngredients(collected, level.Required);
            hud.PulseIngredient();
            GameAudio.Play(Sfx.Pickup, 0.9f, 1f + Mathf.Min(collected, 10) * 0.02f);
            if (collected >= level.Required && !completeAnnounced)
            {
                completeAnnounced = true;
                hud.Flash("All " + IngredientInfo.Name(level.Ingredient) + "! Go to the finish!", FiestaPalette.Green, 2f);
            }
            else
            {
                string message = string.IsNullOrEmpty(level.PickupMessage) ? "+1 " + IngredientInfo.Name(level.Ingredient) : level.PickupMessage;
                hud.Flash(message, IngredientInfo.Color(level.Ingredient), string.IsNullOrEmpty(level.PickupMessage) ? 0.9f : 1.3f);
            }
            MessageService.SendTrigger(MessageTriggerType.Pickup, collected);
        }

        public void HandleObstacleHit()
        {
            HandleObstacleHit("Bonk! Bagal muna!");
        }

        public void HandleObstacleHit(string message)
        {
            if (state != RaceState.Racing) return;
            hud.Flash(message, FiestaPalette.Orange, 0.9f);
        }

        public void HandleCoinCollected(int value)
        {
            if (state != RaceState.Racing) return;
            coins += value;
            CoinWallet.Add(value);
            if (coinHud) coinHud.Bounce();
            if (AllCoins) hud.Flash("Masinop! Lahat ng piso!", FiestaPalette.Yellow, 1.6f);
        }

        void Win()
        {
            state = RaceState.Finished;
            int stars = level.StarsFor(timeLeft);
            SaveSystem.RecordRun(level, true, stars, elapsed, collected, "Cleared with " + SaveSystem.FormatTime(timeLeft) + " left");
            CoinWallet.RecordLevel(level.Number, coins, coinTotal);
            IngredientInventory.Record(level, collected);
            if (progress) progress.Refresh(true);
            string coinNote = "";
            StartCoroutine(FinishRoutine(true, stars, "The " + IngredientInfo.Name(level.Ingredient) + " is ready for the halo-halo! " + SaveSystem.FormatTime(timeLeft) + " to spare." + coinNote));
        }

        void Lose(string reason)
        {
            if (state == RaceState.Finished) return;
            state = RaceState.Finished;
            SaveSystem.RecordRun(level, false, 0, elapsed, collected, reason);
            CoinWallet.RecordLevel(level.Number, coins, coinTotal);
            StartCoroutine(FinishRoutine(false, 0, reason));
        }

        IEnumerator FinishRoutine(bool won, int stars, string reason)
        {
            HaloKartInput.Locked = true;
            if (won)
            {
                MessageService.SendTrigger(MessageTriggerType.LevelComplete);
                GameAudio.Play(Sfx.Fanfare, 0.9f);
                hud.Flash("FINISH!", FiestaPalette.Yellow, 1.6f);
                SpawnConfetti();
            }
            else
            {
                GameAudio.Play(Sfx.Lose, 0.8f);
                hud.Flash(timeLeft <= 0f ? "Time's Up!" : "Missing Ingredients!", FiestaPalette.Orange, 1.6f);
            }
            // Level 5 cleared: fade the music out (1 s); Halo Halo Song restarts when Nelar reaches the barangay.
            if (won && IsFinalLevel) MusicManager.FadeOutForFinale(1f);
            else MusicManager.DimForResults(true);
            float t = 0f;
            while (t < 1.6f)
            {
                t += Time.deltaTime;
                if (kart)
                {
                    var body = kart.Rigidbody;
                    body.linearVelocity = Vector3.Lerp(body.linearVelocity, new Vector3(0f, body.linearVelocity.y, 0f), Time.deltaTime * 2f);
                }
                yield return null;
            }
            if (kart) kart.SetCanMove(false);
            hud.SetVisible(false);
            if (minimap) minimap.SetVisible(false);
            if (hudButtons) hudButtons.SetVisible(false);
            if (coinHud) coinHud.SetVisible(false);
            CursorManager.OpenMenu(this);
            ResultsScreen3D.Show(this, won, stars, reason, elapsed, collected);
            if (won)
            {
                yield return new WaitForSeconds(0.6f);
                SpawnConfetti();
            }
        }

        void SpawnConfetti()
        {
            var assets = GameAssets.Instance;
            Vector3 center = kart ? kart.transform.position : transform.position;
            Vector3 forward = kart ? kart.transform.forward : Vector3.forward;
            for (int i = 0; i < 3; i++)
            {
                Vector3 offset = Quaternion.Euler(0f, -50f + i * 50f, 0f) * forward * 3.5f + Vector3.up * 1.5f;
                if (assets && assets.confettiPrefab)
                {
                    var confetti = Instantiate(assets.confettiPrefab, center + offset, Quaternion.identity);
                    foreach (var system in confetti.GetComponentsInChildren<ParticleSystem>()) system.Play();
                    Destroy(confetti, 6f);
                }
                else
                {
                    ParticleFactory.PickupBurst(center + offset, FiestaPalette.Bunting[i % FiestaPalette.Bunting.Length]);
                }
            }
            StartCoroutine(ConfettiPops());
        }

        IEnumerator ConfettiPops()
        {
            for (int i = 0; i < 4; i++)
            {
                GameAudio.Play(Sfx.ConfettiPop, 0.8f, Random.Range(0.9f, 1.2f));
                yield return new WaitForSecondsRealtime(Random.Range(0.12f, 0.3f));
            }
        }

        public void RespawnAtCheckpoint()
        {
            if (!kart || state == RaceState.Finished) return;
            Transform target = lastCheckpoint && lastCheckpoint.respawnPoint ? lastCheckpoint.respawnPoint : startPoint;
            if (!target) return;
            var body = kart.Rigidbody;
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            kart.ClearPowerups();
            body.position = target.position + Vector3.up * 0.5f;
            body.rotation = target.rotation;
            kart.transform.SetPositionAndRotation(target.position + Vector3.up * 0.5f, target.rotation);
            var hop = kart.GetComponent<KartHop>();
            if (hop) hop.ResetDrift();
            if (chaseCamera) chaseCamera.SnapToTarget();
            GameAudio.Play(Sfx.Whoosh, 0.6f);
            hud.Flash("Back on track!", FiestaPalette.Cyan, 1f);
        }

        public void TogglePause()
        {
            if (state == RaceState.Finished || SettingsPopup.IsOpen) return;
            if (minimap && minimap.FullOpen) minimap.CloseFull();
            paused = !paused;
            Time.timeScale = paused ? 0f : 1f;
            AudioListener.pause = paused;
            HaloKartInput.Locked = paused;
            pause.Show(paused);
            hud.SetVisible(!paused);
            if (minimap) minimap.SetVisible(!paused);
            if (hudButtons) hudButtons.SetVisible(!paused);
            if (coinHud) coinHud.SetVisible(!paused);
            // Music (theme or phone song) pauses with AudioListener.pause above and resumes when the menu closes.
        }

        public void RestartLevel()
        {
            LoadScene(SceneManager.GetActiveScene().name);
        }

        public void GoToMenu()
        {
            HubSave.ReturnLevel = level.Number;
            LoadScene(Application.CanStreamedLevelBeLoaded(LevelCatalog.HubScene) ? LevelCatalog.HubScene : LevelCatalog.MainMenuScene);
        }

        void LoadScene(string sceneName)
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
            HaloKartInput.Locked = false;
            SceneLoader.Load(sceneName);
        }
    }
}
