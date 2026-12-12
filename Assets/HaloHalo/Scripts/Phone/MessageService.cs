using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace HaloHaloRush
{
    /// <summary>
    /// The one place every level sends its text messages through.
    /// Lives on the PhoneSystem prefab; all calls are static so any script can use them.
    /// New messages go into the phone's history and raise OnMessageReceived (the banner and the
    /// Messages app listen to it). With PhoneSystem.useLegacyPopups on, messages go to the old
    /// PhoneMessageUI card instead, so the old behaviour can be restored without code changes.
    /// </summary>
    public class MessageService : MonoBehaviour
    {
        /// <summary>Raised for every message that arrives on the phone.</summary>
        public static event Action<MessageData> OnMessageReceived;

        /// <summary>Raised when the history or the read state changes (new level, message read...).</summary>
        public static event Action OnHistoryChanged;

        static MessageService instance;
        static readonly List<MessageData> history = new List<MessageData>();
        static readonly HashSet<MessageData> fired = new HashSet<MessageData>();
        static LevelMessages current;
        static int currentLevel;
        static int serial;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            OnMessageReceived = null;
            OnHistoryChanged = null;
            history.Clear();
            fired.Clear();
            current = null;
            currentLevel = 0;
            serial = 0;
            instance = null;
        }

        void Awake()
        {
            if (!instance) instance = this;
        }

        void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        /// <summary>True when the old bottom-right card and MGA MENSAHE window are used instead of the phone.</summary>
        public static bool Legacy => PhoneSystem.LegacyPopups;

        /// <summary>Messages received in the current level, oldest first.</summary>
        public static IReadOnlyList<MessageData> History => history;

        /// <summary>The LevelMessages asset of the level being played (may be null).</summary>
        public static LevelMessages Current => current;

        public static int CurrentLevel => currentLevel;

        /// <summary>Number of unread messages, shown on the red badges.</summary>
        public static int Unread
        {
            get
            {
                if (Legacy) return PhoneMessageUI.Unread;
                int n = 0;
                foreach (var m in history) if (!m.read) n++;
                return n;
            }
        }

        /// <summary>Called by LevelManager when a level (or a restart) begins: clears history and unread count.</summary>
        public static void BeginLevel(int levelNumber)
        {
            currentLevel = levelNumber;
            current = PhoneSystem.Instance ? PhoneSystem.Instance.MessagesFor(levelNumber) : null;
            history.Clear();
            fired.Clear();
            OnHistoryChanged?.Invoke();
            if (Legacy) PhoneMessageUI.Ensure();
        }

        /// <summary>Sends one message to the phone. The message is copied, so assets are never modified.</summary>
        public static void Send(MessageData msg)
        {
            if (msg == null) return;
            var copy = msg.CopyFilled(0);
            if (Legacy)
            {
                LegacySend(new List<MessageData> { copy }, false);
                return;
            }
            Deliver(copy);
        }

        /// <summary>Sends every line stored under a key (e.g. "Msg_L5_ShopShort"); {missing} is replaced by the given number.</summary>
        public static void SendKey(string key, int missing = 0, bool important = false)
        {
            var list = Resolve(key, missing);
            if (Legacy)
            {
                LegacySend(list, important);
                return;
            }
            foreach (var m in list) Deliver(m);
        }

        /// <summary>
        /// Sends the lines whose trigger matches. Checkpoint and Pickup need an exact value;
        /// Time fires once the elapsed seconds reach the value. Each of those fires only once per level.
        /// </summary>
        public static void SendTrigger(MessageTriggerType type, int value = 0)
        {
            var list = new List<MessageData>();
            if (current)
            {
                foreach (var m in current.messages)
                {
                    if (m == null || m.trigger != type) continue;
                    bool once = type == MessageTriggerType.Checkpoint || type == MessageTriggerType.Pickup || type == MessageTriggerType.Time;
                    if ((type == MessageTriggerType.Checkpoint || type == MessageTriggerType.Pickup) && m.triggerValue != value) continue;
                    if (type == MessageTriggerType.Time && value < m.triggerValue) continue;
                    if (once)
                    {
                        if (fired.Contains(m)) continue;
                        fired.Add(m);
                    }
                    list.Add(m.CopyFilled(0));
                }
            }
            else if (type == MessageTriggerType.LevelStart || type == MessageTriggerType.LevelComplete)
            {
                foreach (var key in FallbackKeys(type)) list.AddRange(Resolve(key, 0));
            }
            if (list.Count == 0) return;
            if (Legacy)
            {
                LegacySend(list, type == MessageTriggerType.LevelStart);
                return;
            }
            foreach (var m in list) Deliver(m);
        }

        /// <summary>Called every frame while racing so "Time" messages arrive at the right second.</summary>
        public static void TickRaceTime(float elapsedSeconds)
        {
            if (!current) return;
            foreach (var m in current.messages)
            {
                if (m != null && m.trigger == MessageTriggerType.Time && !fired.Contains(m) && elapsedSeconds >= m.triggerValue)
                {
                    SendTrigger(MessageTriggerType.Time, Mathf.FloorToInt(elapsedSeconds));
                    return;
                }
            }
        }

        /// <summary>
        /// Level intro: sends the LevelStart messages and waits (without pausing the game) until the
        /// banner has shown them. Enter, Space, A or a click skips the wait. In legacy mode it shows the
        /// old OK popups exactly like before.
        /// </summary>
        public static IEnumerator PlayLevelStart()
        {
            if (Legacy)
            {
                var keys = current ? current.StartKeys() : FallbackKeys(MessageTriggerType.LevelStart);
                foreach (var key in keys) yield return PhoneMessageUI.ShowImportant(key);
                yield break;
            }
            SendTrigger(MessageTriggerType.LevelStart);
            yield return null;
            float waited = 0f;
            while (PhoneBanner.Busy && waited < 45f)
            {
                waited += Time.unscaledDeltaTime;
                if (waited > 0.35f && SkipPressed()) yield break;
                yield return null;
            }
        }

        /// <summary>Tab key: opens the phone on the Messages app (or the old MGA MENSAHE window in legacy mode).</summary>
        public static void OpenHistory()
        {
            if (Legacy) MessageHistory.Open();
            else PhoneSystem.OpenApp(PhoneUI.Page.Messages);
        }

        /// <summary>HUD Phone button: toggles the phone (or the old history window in legacy mode).</summary>
        public static void TogglePhone()
        {
            if (Legacy) MessageHistory.Toggle();
            else PhoneSystem.Toggle();
        }

        /// <summary>Marks every message from one sender as read (when its chat thread is open).</summary>
        public static void MarkRead(string speaker)
        {
            bool changed = false;
            foreach (var m in history)
            {
                if (!m.read && m.speaker == speaker)
                {
                    m.read = true;
                    changed = true;
                }
            }
            if (changed) OnHistoryChanged?.Invoke();
        }

        public static void MarkAllRead()
        {
            if (Legacy)
            {
                PhoneMessageUI.MarkAllRead();
                return;
            }
            bool changed = false;
            foreach (var m in history)
            {
                if (!m.read)
                {
                    m.read = true;
                    changed = true;
                }
            }
            if (changed) OnHistoryChanged?.Invoke();
        }

        static void Deliver(MessageData msg)
        {
            if (!msg.avatar && DialogueData.Instance) msg.avatar = DialogueData.Instance.PortraitFor(msg.speaker);
            msg.timeLabel = PhoneSystem.ClockLabel;
            msg.read = false;
            msg.serial = ++serial;
            history.Add(msg);
            OnMessageReceived?.Invoke(msg);
            OnHistoryChanged?.Invoke();
        }

        // Looks the key up in the level's asset first, then falls back to the old DialogueData asset.
        static List<MessageData> Resolve(string key, int missing)
        {
            var list = new List<MessageData>();
            if (string.IsNullOrEmpty(key)) return list;
            if (current)
                foreach (var m in current.WithKey(key)) list.Add(m.CopyFilled(missing));
            if (list.Count > 0) return list;
            var data = DialogueData.Instance;
            var conversation = data ? data.Find(key) : null;
            if (conversation == null) return list;
            foreach (var e in conversation.entries) list.Add(new MessageData(e.speaker, e.filipino, e.english) { key = key }.CopyFilled(missing));
            return list;
        }

        static List<string> FallbackKeys(MessageTriggerType type)
        {
            var keys = new List<string>();
            if (type == MessageTriggerType.LevelStart)
            {
                keys.Add("Msg_L" + currentLevel + "_Start");
                if (currentLevel == 1) keys.Add("Msg_L1_Coins");
            }
            else if (type == MessageTriggerType.LevelComplete) keys.Add("Msg_L" + currentLevel + "_Complete");
            return keys;
        }

        static void LegacySend(List<MessageData> list, bool important)
        {
            if (list.Count == 0) return;
            if (important && instance)
            {
                var old = new List<PhoneMessageUI.Message>();
                foreach (var m in list) old.Add(PhoneMessageUI.Make(m.speaker, m.tagalog, m.english, true));
                instance.StartCoroutine(PhoneMessageUI.ShowImportant(old));
                return;
            }
            foreach (var m in list) PhoneMessageUI.SendMessage(PhoneMessageUI.Make(m.speaker, m.tagalog, m.english, false));
        }

        static bool SkipPressed()
        {
            bool click = Input.GetMouseButtonDown(0) && !WorldPointer.OverUI;
            return click || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.JoystickButton0);
        }
    }
}
