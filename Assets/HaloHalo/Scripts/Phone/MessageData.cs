using System;
using UnityEngine;

namespace HaloHaloRush
{
    /// <summary>What makes a level send a message to the player's phone.</summary>
    public enum MessageTriggerType
    {
        /// <summary>Sent during the level intro, before the countdown.</summary>
        LevelStart,
        /// <summary>Sent when the player passes checkpoint number triggerValue (1 = first checkpoint).</summary>
        Checkpoint,
        /// <summary>Sent when the player has collected triggerValue ingredients.</summary>
        Pickup,
        /// <summary>Sent triggerValue seconds after "GO!".</summary>
        Time,
        /// <summary>Sent by a MessageTrigger zone in the scene whose conversationId equals the message key.</summary>
        Zone,
        /// <summary>Sent when the player wins the level.</summary>
        LevelComplete,
        /// <summary>Sent by a script using the message key (for example the Level 5 shop).</summary>
        Event
    }

    /// <summary>
    /// One text message: who sent it, their avatar, the Tagalog line and its English translation.
    /// Stored inside a LevelMessages asset; copies of it are kept in the phone's history at runtime.
    /// </summary>
    [Serializable]
    public class MessageData
    {
        [Tooltip("Groups lines that are sent together, e.g. Msg_L1_Start. MessageTrigger zones and scripts send by this key.")]
        public string key;
        public string speaker;
        [Tooltip("Optional. When empty, the portrait from DialogueData is used.")]
        public Sprite avatar;
        [TextArea(2, 5)] public string tagalog;
        [TextArea(2, 5)] public string english;
        public MessageTriggerType trigger = MessageTriggerType.Event;
        [Tooltip("Checkpoint number, pickup count or seconds after GO, depending on the trigger.")]
        public int triggerValue;

        // Runtime-only state of a received copy; never saved into the asset.
        [NonSerialized] public string timeLabel;
        [NonSerialized] public bool read;
        [NonSerialized] public int serial;

        public MessageData()
        {
        }

        public MessageData(string speaker, string tagalog, string english)
        {
            this.speaker = speaker;
            this.tagalog = tagalog;
            this.english = english;
        }

        /// <summary>Number of characters the player has to read; drives how long the banner stays.</summary>
        public int ReadLength => Mathf.Max(tagalog != null ? tagalog.Length : 0, english != null ? english.Length : 0);

        /// <summary>Makes a runtime copy with {coins} and {missing} replaced, so the asset itself is never changed.</summary>
        public MessageData CopyFilled(int missing)
        {
            var copy = (MessageData)MemberwiseClone();
            copy.tagalog = CoinWallet.Fill(tagalog, missing);
            copy.english = CoinWallet.Fill(english, missing);
            copy.read = false;
            copy.timeLabel = null;
            copy.serial = 0;
            return copy;
        }
    }
}
