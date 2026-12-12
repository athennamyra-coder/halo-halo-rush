using System.Collections.Generic;
using UnityEngine;

namespace HaloHaloRush
{
    /// <summary>
    /// All the text messages of one level (Level1Messages ... Level5Messages).
    /// Edit the lines and their triggers in the Inspector; no code changes are needed.
    /// </summary>
    [CreateAssetMenu(menuName = "Halo-Halo Rush/Phone/Level Messages", fileName = "LevelMessages")]
    public class LevelMessages : ScriptableObject
    {
        [Tooltip("Level number from LevelCatalog (1-5).")]
        public int levelNumber = 1;

        [Tooltip("Phone clock when the level starts, in minutes after midnight (450 = 7:30 AM).")]
        public int clockStartMinutes = 450;

        public List<MessageData> messages = new List<MessageData>();

        /// <summary>Every line sent together under this key, in list order.</summary>
        public List<MessageData> WithKey(string key)
        {
            var list = new List<MessageData>();
            if (string.IsNullOrEmpty(key)) return list;
            foreach (var m in messages)
                if (m != null && m.key == key) list.Add(m);
            return list;
        }

        /// <summary>The distinct keys of the level-start lines, in list order (used by the old popup roll-back).</summary>
        public List<string> StartKeys()
        {
            var keys = new List<string>();
            foreach (var m in messages)
                if (m != null && m.trigger == MessageTriggerType.LevelStart && !string.IsNullOrEmpty(m.key) && !keys.Contains(m.key)) keys.Add(m.key);
            return keys;
        }
    }
}
