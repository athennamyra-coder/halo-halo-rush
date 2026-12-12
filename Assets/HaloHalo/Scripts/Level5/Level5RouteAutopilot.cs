#if UNITY_EDITOR
using System.Text;
using KartGame.KartSystems;
using UnityEngine;
using UnityEngine.UI;

namespace HaloHaloRush
{
    public class Level5RouteAutopilot : BaseInput
    {
        public bool drive = true;
        public bool reverse;
        public bool autoConfirm = true;
        public bool autoBuy = true;
        public float lateralAim;
        public Vector3[] probes = new Vector3[0];
        public float probeOffset = 13f;
        public float cruiseSpeed = 18f;
        public float corridorLimit = 9.7f;
        public float maxLateral;
        public float maxLateralAt;
        public int stuckEvents;
        public int jumps;
        public int leftRoute;
        public int wrongWayEvents;
        public int checkpointsSeen;
        public bool finished;
        readonly StringBuilder log = new StringBuilder();
        ArcadeKart kart;
        Level5RouteGuide guide;
        LevelManager manager;
        TrackPath track;
        int lastNext = -1;
        RaceState lastState = RaceState.Intro;
        bool stateKnown;
        bool lastWrong;
        bool lastReady;
        bool lastShopOpen;
        float recover;
        float slowTime;
        float uiTimer;
        Vector3 lastPosition;
        bool hasLast;
        float outsideTime;

        public static Level5RouteAutopilot Instance { get; private set; }

        public string Report => log.ToString();

        void Awake()
        {
            Instance = this;
            kart = GetComponent<ArcadeKart>();
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void Note(string text)
        {
            float d = guide ? guide.Progress : 0f;
            log.Append(Time.time.ToString("F1")).Append("s d=").Append(d.ToString("F0")).Append("  ").AppendLine(text);
        }

        bool Ready()
        {
            if (!manager) manager = LevelManager.Instance;
            if (!guide) guide = Level5RouteGuide.Instance;
            if (!track && manager) track = manager.track;
            return kart && manager && guide && track;
        }

        float LateralAim()
        {
            if (!guide || track == null) return lateralAim;
            float length = track.Length;
            float d = Mathf.Repeat(guide.Progress, length);
            for (int i = 0; i < probes.Length; i++)
            {
                float start = probes[i].x - 6f;
                float end = probes[i].y + 4f;
                float rel = Mathf.Repeat(d - start, length);
                if (rel <= end - start) return probes[i].z * probeOffset;
            }
            return lateralAim;
        }

        public override InputData GenerateInput()
        {
            if (!drive || !Ready()) return new InputData();
            var body = kart.Rigidbody;
            Vector3 position = kart.transform.position;
            float speed = body.linearVelocity.magnitude;
            float length = track.Length;
            float progress = guide.Progress;
            float sign = reverse ? -1f : 1f;
            float look = 7f + speed * 0.55f;
            Vector3 aim = track.Sample(Mathf.Repeat(progress + sign * look, length), out Vector3 forward);
            aim += track.Right(forward) * LateralAim();
            Vector3 to = aim - position;
            to.y = 0f;
            Vector3 facing = kart.transform.forward;
            facing.y = 0f;
            float angle = Vector3.SignedAngle(facing, to, Vector3.up);
            float turn = Mathf.Clamp(angle / 28f, -1f, 1f);
            track.Sample(Mathf.Repeat(progress, length), out Vector3 now);
            track.Sample(Mathf.Repeat(progress + sign * (10f + speed), length), out Vector3 ahead);
            now.y = 0f;
            ahead.y = 0f;
            float bend = Vector3.Angle(now, ahead);
            float target = Mathf.Lerp(cruiseSpeed, 7f, Mathf.InverseLerp(12f, 75f, bend));
            if (recover > 0f)
            {
                recover -= Time.fixedDeltaTime;
                return new InputData { Brake = true, TurnInput = -turn };
            }
            bool moving = manager.State == RaceState.Racing && !manager.Paused && !manager.Talking;
            if (moving && speed < 0.8f) slowTime += Time.fixedDeltaTime;
            else slowTime = 0f;
            if (slowTime > 2.2f)
            {
                slowTime = 0f;
                recover = 1.1f;
                stuckEvents++;
                Note("STUCK at " + position.ToString("F1") + ", backing up");
            }
            bool accelerate = speed < target;
            bool brake = speed > target + 3f;
            if (Mathf.Abs(angle) > 80f)
            {
                accelerate = true;
                brake = false;
                turn = Mathf.Sign(angle);
            }
            return new InputData { Accelerate = accelerate, Brake = brake, TurnInput = turn };
        }

        void Update()
        {
            if (!Ready()) return;
            HandleUi();
            Watch();
        }

        void HandleUi()
        {
            bool shop = FinalShopPurchase.IsOpen;
            if (shop != lastShopOpen)
            {
                lastShopOpen = shop;
                Note(shop ? "SHOP opened, coins " + CoinWallet.Balance : "SHOP closed");
            }
            if (!PhoneMessageUI.Blocking && !shop)
            {
                uiTimer = 0f;
                return;
            }
            uiTimer += Time.unscaledDeltaTime;
            if (uiTimer < 0.7f) return;
            uiTimer = 0f;
            if (shop && autoBuy)
            {
                foreach (var button in FindObjectsByType<Button>(FindObjectsSortMode.None))
                {
                    if (!button.isActiveAndEnabled || !button.interactable) continue;
                    if (button.name != "YeloButton" && button.name != "GatasButton") continue;
                    Note("BUY " + button.name);
                    button.onClick.Invoke();
                    return;
                }
                return;
            }
            if (PhoneMessageUI.Blocking && autoConfirm)
            {
                foreach (var button in FindObjectsByType<Button>(FindObjectsSortMode.None))
                {
                    if (!button.isActiveAndEnabled || button.name != "OkButton") continue;
                    Note("OK on phone message");
                    button.onClick.Invoke();
                    return;
                }
            }
        }

        void Watch()
        {
            if (!stateKnown || manager.State != lastState)
            {
                stateKnown = true;
                lastState = manager.State;
                Note("STATE " + lastState);
                if (lastState == RaceState.Finished) finished = true;
            }
            if (manager.NextCheckpoint != lastNext)
            {
                if (lastNext >= 0)
                {
                    checkpointsSeen++;
                    Note("CHECKPOINT " + manager.NextCheckpoint + "/" + manager.Checkpoints.Count + " passed");
                }
                lastNext = manager.NextCheckpoint;
            }
            if (guide.WrongWay != lastWrong)
            {
                lastWrong = guide.WrongWay;
                if (lastWrong) wrongWayEvents++;
                Note(lastWrong ? "WRONG WAY shown" : "wrong way cleared");
            }
            if (CoinWallet.FinalReady != lastReady)
            {
                lastReady = CoinWallet.FinalReady;
                Note("FINAL READY " + lastReady);
            }
            Vector3 position = kart.transform.position;
            if (hasLast && (position - lastPosition).sqrMagnitude > 64f)
            {
                jumps++;
                Note("TELEPORT from " + lastPosition.ToString("F1") + " to " + position.ToString("F1") + " facing " + kart.transform.forward.ToString("F2"));
            }
            lastPosition = position;
            hasLast = true;
            if (manager.State != RaceState.Racing || manager.Talking) return;
            float length = track.Length;
            Vector3 center = track.Sample(Mathf.Repeat(guide.Progress, length), out Vector3 forward);
            Vector3 offset = position - center;
            float lateral = Mathf.Abs(Vector3.Dot(offset, track.Right(forward)));
            if (lateral > maxLateral)
            {
                maxLateral = lateral;
                maxLateralAt = guide.Progress;
            }
            bool outside = lateral > corridorLimit || offset.y < -3.5f;
            outsideTime = outside ? outsideTime + Time.deltaTime : 0f;
            if (outsideTime > 0.5f && outsideTime - Time.deltaTime <= 0.5f)
            {
                leftRoute++;
                Note("OFF ROUTE lateral " + lateral.ToString("F1") + " dy " + offset.y.ToString("F1") + " at " + position.ToString("F1"));
            }
        }
    }
}
#endif
