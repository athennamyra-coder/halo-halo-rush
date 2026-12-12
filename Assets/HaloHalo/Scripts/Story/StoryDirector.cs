using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace HaloHaloRush
{
    public class StoryDirector : MonoBehaviour
    {
        public VillagerNpc nena;
        public VillagerNpc titoNpc;
        public StoryCharacter tita;
        public StoryCharacter tito;
        public List<VillagerNpc> villagers = new List<VillagerNpc>();
        public List<DiscoveryItem> items = new List<DiscoveryItem>();
        public Transform shopFocus;
        public Transform dessertSpot;

        public static StoryDirector Instance { get; private set; }

        HubManager manager;
        QuestMarker marker;
        VillagerNpc nearestNpc;
        bool inCutscene;
        bool skippingEnding;
        HaloHaloDessert dessert;
        VillagerNpc dialoguePartner;
        DialogueCamera dialogueCamera;
        int greetingCycle;

        public bool InCutscene => inCutscene;
        public bool Busy => inCutscene || (DialogueUI.Instance && DialogueUI.Instance.IsOpen);
        public int TotalItems => items.Count;
        public VillagerNpc NearestNpc => nearestNpc;

        EndingMusicTrigger musicTrigger;

        void Awake()
        {
            Instance = this;
            musicTrigger = GetComponent<EndingMusicTrigger>();
            if (!musicTrigger) musicTrigger = gameObject.AddComponent<EndingMusicTrigger>();
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        IEnumerator Start()
        {
            manager = HubManager.Instance;
            yield return null;
            DialogueUI.Ensure();
            marker = QuestMarker.Create();
            dialogueCamera = DialogueCamera.For(MainCamera);
            manager.RefreshStory();
            if (HubSave.PlayEnding)
            {
                HubSave.PlayEnding = false;
                StorySave.IntroSeen = true;
                StartCoroutine(HomecomingEnding());
            }
            else if (!StorySave.IntroSeen) StartCoroutine(IntroCutscene());
        }

        public Vector3? QuestTarget(out bool known)
        {
            known = false;
            var step = StoryObjectives.Current;
            if ((step == StoryStep.TalkToNena || step == StoryStep.ReturnToNena) && nena)
            {
                known = true;
                return nena.Position;
            }
            if (!StoryObjectives.HasDirections(step) || !StorySave.DirectionsGiven((int)step) || !manager) return null;
            int level = StoryObjectives.TargetLevel(step);
            if (level == HubSave.SecretLevel && manager.SecretEntrance)
            {
                known = true;
                return manager.SecretEntrance.DoorPosition;
            }
            foreach (var e in manager.Entrances)
            {
                if (e && e.kind == EntranceKind.Main && e.levelNumber == level)
                {
                    known = true;
                    return e.DoorPosition;
                }
            }
            return null;
        }

        void Update()
        {
            if (!manager || !manager.Player || !marker) return;
            var target = QuestTarget(out bool known);
            if (known && target.HasValue && !inCutscene && !dialoguePartner) marker.Show(target.Value + (StoryObjectives.Current == StoryStep.TalkToNena || StoryObjectives.Current == StoryStep.ReturnToNena ? Vector3.up * 1.5f : Vector3.up * 2f));
            else marker.Hide();

            nearestNpc = null;
            if (!Busy && !HubPlayer.Locked)
            {
                float best = float.MaxValue;
                Vector3 p = manager.Player.transform.position;
                foreach (var npc in AllNpcs())
                {
                    if (!npc) continue;
                    float d = Vector3.Distance(p, npc.Position);
                    if (d < npc.talkRadius && d < best)
                    {
                        best = d;
                        nearestNpc = npc;
                    }
                }
            }
        }

        IEnumerable<VillagerNpc> AllNpcs()
        {
            if (nena) yield return nena;
            if (titoNpc) yield return titoNpc;
            foreach (var v in villagers) yield return v;
        }

        public bool TryTalk()
        {
            return TalkTo(nearestNpc);
        }

        public bool TalkTo(VillagerNpc npc)
        {
            if (Busy || !npc || HubPlayer.Locked) return false;
            if (npc.isNena) TalkToNena();
            else if (npc == titoNpc) TalkToTito();
            else TalkToVillager(npc);
            return true;
        }

        void BeginDialogue(VillagerNpc npc = null)
        {
            HubPlayer.Locked = true;
            if (!npc || inCutscene) return;
            dialoguePartner = npc;
            manager.Player.FaceTowards(npc.transform.position);
            var character = npc.GetComponent<StoryCharacter>();
            Transform head = character && character.portraitAnchor ? character.portraitAnchor : npc.portrait;
            if (dialogueCamera) dialogueCamera.Begin(head, npc.transform, manager.Player.transform, manager.hubCamera);
        }

        void EndDialogue()
        {
            if (dialoguePartner)
            {
                dialoguePartner = null;
                if (dialogueCamera && !inCutscene) dialogueCamera.End(manager.hubCamera);
            }
            if (!inCutscene) HubPlayer.Locked = false;
            manager.RefreshStory();
        }

        void TalkToVillager(VillagerNpc npc)
        {
            BeginDialogue(npc);
            var step = StoryObjectives.Current;
            string hint = StoryObjectives.Hint(step);
            var script = new List<DialogueLine>();
            if (string.IsNullOrEmpty(hint) || step == StoryStep.Finished)
            {
                script.Add(new DialogueLine(npc.displayName, StoryObjectives.GenericGreetings[(npc.greetingIndex + greetingCycle++) % StoryObjectives.GenericGreetings.Length], npc.portrait));
            }
            else
            {
                script.Add(new DialogueLine(npc.displayName, StoryObjectives.GenericGreetings[(npc.greetingIndex + greetingCycle++) % StoryObjectives.GenericGreetings.Length], npc.portrait));
                script.Add(new DialogueLine(npc.displayName, hint, npc.portrait));
            }
            DialogueUI.Instance.Play(script, () =>
            {
                GiveDirections(step);
                EndDialogue();
            });
        }

        void GiveDirections(StoryStep step)
        {
            if (!StoryObjectives.HasDirections(step) || StorySave.DirectionsGiven((int)step)) return;
            StorySave.GiveDirections((int)step);
            manager.Toast("May palatandaan na sa mapa!", new Color(1f, 0.85f, 0.3f));
            GameAudio.Play(Sfx.Star, 0.7f);
        }

        void TalkToTito()
        {
            BeginDialogue(titoNpc);
            var step = StoryObjectives.Current;
            var portrait = titoNpc.portrait;
            string name = StoryObjectives.TitoName;
            var script = new List<DialogueLine>();
            bool praise = false;
            if (!StorySave.TitoMet && step <= StoryStep.FindLevel1)
            {
                script.Add(new DialogueLine(name, StoryObjectives.TitoFirstLine, portrait));
                if (step == StoryStep.TalkToNena) script.Add(new DialogueLine(name, StoryObjectives.Hint(step), portrait));
            }
            else if (step >= StoryStep.FindLevel2 && !StorySave.TitoPraised)
            {
                praise = true;
                script.Add(new DialogueLine(name, StoryObjectives.TitoAfterLevel1Line, portrait));
                string hint = step == StoryStep.FindLevel2 ? null : StoryObjectives.Hint(step);
                if (!string.IsNullOrEmpty(hint)) script.Add(new DialogueLine(name, hint, portrait));
            }
            else
            {
                script.Add(new DialogueLine(name, StoryObjectives.TitoGenericLine, portrait));
                string hint = StoryObjectives.Hint(step);
                if (!string.IsNullOrEmpty(hint)) script.Add(new DialogueLine(name, hint, portrait));
            }
            if (tito) tito.Wave(1.2f);
            DialogueUI.Instance.Play(script, () =>
            {
                StorySave.TitoMet = true;
                if (praise) StorySave.TitoPraised = true;
                GiveDirections(step);
                EndDialogue();
            });
        }

        Transform NenaPortrait => nena ? nena.portrait : null;

        void TalkToNena()
        {
            var step = StoryObjectives.Current;
            if (step == StoryStep.ReturnToNena)
            {
                StartCoroutine(ReplayEnding());
                return;
            }
            BeginDialogue(nena);
            var script = new List<DialogueLine>();
            if (step == StoryStep.TalkToNena)
            {
                script.Add(new DialogueLine(StoryObjectives.NenaName, "Ayan ka na, kaibigan! Salamat at dumating ka.", NenaPortrait));
                script.Add(new DialogueLine(StoryObjectives.NenaName, StoryObjectives.NenaIntroLines[2], NenaPortrait));
            }
            else if (step == StoryStep.Finished)
            {
                script.Add(new DialogueLine(StoryObjectives.NenaName, "Ang sarap ng Halo-Halo natin! Maraming salamat ulit, bayani ng pista!", NenaPortrait));
            }
            else
            {
                int collected = 0;
                for (int i = 1; i <= HubSave.SecretLevel; i++) if (HubSave.LevelWon(i)) collected++;
                script.Add(new DialogueLine(StoryObjectives.NenaName, StoryObjectives.NenaProgressLine, NenaPortrait));
                script.Add(new DialogueLine(StoryObjectives.NenaName, "May " + collected + " na sangkap ka na sa 5. Kaya mo 'yan!", NenaPortrait));
                script.Add(new DialogueLine(StoryObjectives.NenaName, StoryObjectives.Objective(step), NenaPortrait));
            }
            DialogueUI.Instance.Play(script, () =>
            {
                if (step == StoryStep.TalkToNena)
                {
                    StorySave.TalkedToNena = true;
                    manager.Banner("Bagong layunin!", FiestaPalette.Yellow);
                    GameAudio.Play(Sfx.Checkpoint, 0.8f);
                }
                EndDialogue();
            });
        }

        public void OnItemFound(DiscoveryItem item)
        {
            manager.Toast("Natuklasan: " + item.itemName + "! (" + StorySave.ItemsFound + "/" + items.Count + ")", new Color(1f, 0.85f, 0.35f));
            manager.RefreshStory();
        }

        Camera MainCamera => manager.hubCamera ? manager.hubCamera.Camera : Camera.main;

        IEnumerator MoveCamera(Vector3 fromPos, Vector3 fromLook, Vector3 toPos, Vector3 toLook, float duration)
        {
            var cam = MainCamera;
            float t = 0f;
            while (t < duration)
            {
                t += Time.deltaTime;
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / duration));
                Vector3 pos = Vector3.Lerp(fromPos, toPos, k);
                Vector3 look = Vector3.Lerp(fromLook, toLook, k);
                cam.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(look - pos));
                yield return null;
            }
            // Always end exactly on the target (also when skipped with duration 0).
            cam.transform.SetPositionAndRotation(toPos, Quaternion.LookRotation(toLook - toPos));
        }

        void BeginCutscene()
        {
            inCutscene = true;
            HubPlayer.Locked = true;
            if (manager.hubCamera) manager.hubCamera.enabled = false;
            manager.SetHudVisible(false);
            marker.Hide();
            skippingEnding = false;
            HoldToSkip.Show(true);
        }

        void EndCutscene()
        {
            inCutscene = false;
            HubPlayer.Locked = false;
            if (manager.hubCamera)
            {
                manager.hubCamera.enabled = true;
                manager.hubCamera.SnapBehind();
            }
            manager.SetHudVisible(true);
            manager.RefreshStory();
            HoldToSkip.Show(false);
        }

        bool SkipPressed() => HoldToSkip.ConsumeCompleted();

        IEnumerator WaitForDialogue(System.Func<bool> finished)
        {
            while (!finished())
            {
                if (skippingEnding || SkipPressed())
                {
                    skippingEnding = true;
                    DialogueUI.Instance.SkipAll();
                }
                yield return null;
            }
        }

        IEnumerator IntroCutscene()
        {
            yield return new WaitForSeconds(0.4f);
            BeginCutscene();
            var cam = MainCamera;
            Rect area = manager.mapArea;
            Vector3 player = manager.Player.transform.position;
            float ground = player.y;
            Vector3 shop = nena ? nena.Position : player;
            Vector3 aPos = new Vector3(area.xMin + 40f, ground + 70f, area.yMin - 20f);
            Vector3 aLook = new Vector3(area.center.x, ground, area.center.y);
            Vector3 bPos = new Vector3(area.xMax - 60f, ground + 45f, area.yMin + 10f);
            Vector3 bLook = new Vector3(area.center.x + 40f, ground, area.center.y + 20f);
            Vector3 shopForward = nena ? nena.transform.forward : Vector3.forward;
            Vector3 cPos = shop + shopForward * 6f + Vector3.up * 2.4f;
            Vector3 cLook = shop + Vector3.up * 1.4f;
            Vector3 behind = player - manager.Player.transform.forward * 5.2f + Vector3.up * 2.4f;
            Vector3 behindLook = player + manager.Player.transform.forward * 3f + Vector3.up * 1.3f;

            bool skipped = false;
            bool narrationDone = false;
            DialogueUI.Instance.Play(new[] { new DialogueLine(StoryObjectives.NarratorName, StoryObjectives.IntroLines[0]) }, () => narrationDone = true);
            var fly = StartCoroutine(MoveCamera(aPos, aLook, bPos, bLook, 9f));
            float timer = 0f;
            while (!narrationDone || timer < 3f)
            {
                timer += Time.deltaTime;
                if (SkipPressed()) { skipped = true; break; }
                yield return null;
            }
            StopCoroutine(fly);
            if (!skipped)
            {
                yield return MoveCamera(cam.transform.position, cam.transform.position + cam.transform.forward * 20f, cPos, cLook, 2.2f);
                bool nenaDone = false;
                var lines = new List<DialogueLine>();
                foreach (var line in StoryObjectives.NenaIntroLines) lines.Add(new DialogueLine(StoryObjectives.NenaName, line, NenaPortrait));
                if (tita)
                {
                    tita.LookTarget = cam.transform;
                    tita.Wave(2f);
                }
                DialogueUI.Instance.Play(lines, () => nenaDone = true);
                while (!nenaDone)
                {
                    if (SkipPressed()) { skipped = true; break; }
                    yield return null;
                }
            }
            DialogueUI.Instance.SkipAll();
            if (tita) tita.LookTarget = null;
            yield return MoveCamera(cam.transform.position, cam.transform.position + cam.transform.forward * 10f, behind, behindLook, skipped ? 0.6f : 2f);
            StorySave.IntroSeen = true;
            EndCutscene();
            manager.Banner("Layunin: Kausapin si Tita Nena!", FiestaPalette.Yellow);
        }

        IEnumerator HomecomingEnding()
        {
            yield return EndingCutscene();
            // Halo Halo Song keeps playing (looping) through the credits and fades out when they are closed.
            bool creditsClosed = false;
            CreditsPopup.Open(() => creditsClosed = true);
            while (!creditsClosed) yield return null;
            musicTrigger.Finish();
        }

        /// <summary>The ending started by talking to Tita Nena (no credits afterwards).</summary>
        IEnumerator ReplayEnding()
        {
            yield return EndingCutscene();
            musicTrigger.Finish();
        }

        IEnumerator EndingCutscene()
        {
            BeginCutscene();
            var cam = MainCamera;
            Vector3 focus = shopFocus ? shopFocus.position : nena.Position;
            Vector3 forward = nena ? nena.transform.forward : Vector3.forward;
            Vector3 camPos = focus + forward * 6.5f + Vector3.up * 2.6f;
            StageEnding(focus, forward, camPos, cam.transform);
            // Nelar is back at the barangay: Halo Halo Song starts from the beginning.
            musicTrigger.Fire();
            yield return MoveCamera(cam.transform.position, cam.transform.position + cam.transform.forward * 10f, camPos, focus + Vector3.up * 1.3f, 1.8f);
            bool done = false;
            DialogueUI.Instance.Play(new[]
            {
                new DialogueLine(StoryObjectives.NenaName, "Ay, ang dami mong dala! Pinipig, nata de coco, mangga, ube, at saging. Gagawa na tayo ng Halo-Halo!", NenaPortrait),
                new DialogueLine(StoryObjectives.TitoName, "At may yelo at gatas pa, binili mo sa sarili mong ipon! Ang galing!", titoNpc ? titoNpc.portrait : null)
            }, () => done = true);
            yield return WaitForDialogue(() => done);

            Vector3 spot = dessertSpot ? dessertSpot.position : focus + Vector3.up * 1.2f;
            // Close-up while the halo-halo is made: the glass in the middle, Tita Nena right behind it.
            Vector3 wideLook = focus + Vector3.up * 1.3f;
            Vector3 closeLook = spot + Vector3.up * 0.55f;
            if (nena) closeLook += Vector3.ProjectOnPlane(nena.Position - spot, Vector3.up) * 0.3f;
            Vector3 closePos = closeLook + forward * 2.3f + Vector3.up * 0.4f;
            yield return MoveCamera(camPos, wideLook, closePos, closeLook, EndingSkipped() ? 0f : 1.3f);
            yield return BuildDessert(spot, forward);
            float admire = 0f;
            while (admire < 1.4f && !EndingSkipped())
            {
                admire += Time.deltaTime;
                yield return null;
            }
            yield return MoveCamera(closePos, closeLook, camPos, wideLook, EndingSkipped() ? 0f : 1.3f);

            done = false;
            if (tita) tita.Cheering = true;
            if (tito) tito.Cheering = true;
            DialogueUI.Instance.Play(new[]
            {
                new DialogueLine(StoryObjectives.NenaName, StoryObjectives.EndingLine, NenaPortrait),
                new DialogueLine(StoryObjectives.TitoName, "Mabuhay ang bayani ng baryo! Maligayang pista sa ating lahat!", titoNpc ? titoNpc.portrait : null)
            }, () => done = true);
            GameAudio.Play(Sfx.Fanfare, 1f);
            StartCoroutine(Fireworks(focus));
            yield return WaitForDialogue(() => done);
            manager.Banner("MALIGAYANG PISTA!", FiestaPalette.Yellow);
            StorySave.EndingSeen = true;
            if (!skippingEnding) yield return new WaitForSeconds(1.5f);
            if (tita)
            {
                tita.Cheering = false;
                tita.HoldPosition = false;
                tita.LookTarget = null;
            }
            if (tito) tito.ReturnHome();
            EndCutscene();
        }

        void StageEnding(Vector3 focus, Vector3 front, Vector3 camPos, Transform cameraTransform)
        {
            Vector3 side = Vector3.Cross(Vector3.up, front).normalized;
            Vector3 playerSpot = focus + front * 2f - side * 0.9f;
            Vector3 titoSpot = focus + front * 1.9f + side * 1.3f;
            Vector3 toCamera = camPos - playerSpot;
            toCamera.y = 0f;
            manager.Player.Teleport(new Vector3(playerSpot.x, manager.Player.transform.position.y, playerSpot.z), Quaternion.LookRotation(toCamera.normalized, Vector3.up));
            if (tito)
            {
                Vector3 titoFacing = camPos - titoSpot;
                titoFacing.y = 0f;
                tito.PlaceAt(new Vector3(titoSpot.x, tita ? tita.transform.position.y : focus.y, titoSpot.z), Quaternion.LookRotation(titoFacing.normalized, Vector3.up));
                tito.HoldPosition = true;
                tito.LookTarget = cameraTransform;
            }
            if (tita)
            {
                tita.HoldPosition = true;
                tita.LookTarget = cameraTransform;
            }
        }

        /// <summary>True once the player held skip during the ending (also while no dialogue is open).</summary>
        bool EndingSkipped()
        {
            if (!skippingEnding && SkipPressed()) skippingEnding = true;
            return skippingEnding;
        }

        /// <summary>The 3D halo-halo (HaloHaloDessert): a tall footed glass on a saucer, filled layer by layer,
        /// with an ube scoop and pinipig on top. It stays on the counter after the ending; a replayed ending
        /// replaces it instead of adding a second one.</summary>
        IEnumerator BuildDessert(Vector3 spot, Vector3 front)
        {
            if (dessert) Destroy(dessert.gameObject);
            dessert = HaloHaloDessert.Spawn(spot, front);
            yield return dessert.Assemble(EndingSkipped);
        }

        IEnumerator Fireworks(Vector3 focus)
        {
            var assets = GameAssets.Instance;
            for (int i = 0; i < 10; i++)
            {
                Vector3 burst = focus + Vector3.up * (6f + Random.value * 6f) + new Vector3(Random.Range(-8f, 8f), 0f, Random.Range(-8f, 8f));
                ParticleFactory.PickupBurst(burst, FiestaPalette.Bunting[i % FiestaPalette.Bunting.Length]);
                GameAudio.Play(Sfx.Firework, 0.8f, Random.Range(0.85f, 1.2f));
                if (i % 3 == 0 && assets && assets.confettiPrefab)
                {
                    var confetti = Instantiate(assets.confettiPrefab, focus + Vector3.up * 3f + Random.insideUnitSphere * 2f, Quaternion.identity);
                    Destroy(confetti, 6f);
                    GameAudio.Play(Sfx.ConfettiPop, 0.8f);
                }
                yield return new WaitForSeconds(Random.Range(0.25f, 0.5f));
            }
        }
    }
}
