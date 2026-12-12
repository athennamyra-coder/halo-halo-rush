using System;
using System.Collections.Generic;
using UnityEngine;

namespace HaloHaloRush
{
    [CreateAssetMenu(menuName = "Halo-Halo Rush/Dialogue Data", fileName = "DialogueData")]
    public class DialogueData : ScriptableObject
    {
        public const string EnglishColor = "#6B4C8A";

        [Serializable]
        public class Speaker
        {
            public string name;
            public Sprite portrait;
        }

        [Serializable]
        public class Entry
        {
            public string speaker;
            [TextArea(2, 4)] public string filipino;
            [TextArea(2, 4)] public string english;

            public Entry()
            {
            }

            public Entry(string speaker, string filipino, string english)
            {
                this.speaker = speaker;
                this.filipino = filipino;
                this.english = english;
            }

            public string Text
            {
                get
                {
                    if (string.IsNullOrEmpty(english)) return filipino;
                    if (string.IsNullOrEmpty(filipino)) return english;
                    return filipino + "\n<size=82%><color=" + EnglishColor + "><i>" + english + "</i></color></size>";
                }
            }
        }

        [Serializable]
        public class Conversation
        {
            public string id;
            public List<Entry> entries = new List<Entry>();
        }

        public List<Speaker> speakers = new List<Speaker>();
        public Sprite villagerPortrait;
        public List<Conversation> conversations = new List<Conversation>();

        static DialogueData instance;

        public static DialogueData Instance
        {
            get
            {
                if (!instance) instance = Resources.Load<DialogueData>("DialogueData");
                return instance;
            }
        }

        public Sprite PortraitFor(string speaker)
        {
            if (string.IsNullOrEmpty(speaker)) return null;
            foreach (var s in speakers)
                if (s != null && s.portrait && string.Equals(s.name, speaker, StringComparison.OrdinalIgnoreCase)) return s.portrait;
            if (speaker == StoryObjectives.NarratorName) return null;
            return villagerPortrait;
        }

        public void SetPortrait(string speaker, Sprite portrait)
        {
            foreach (var s in speakers)
            {
                if (s != null && string.Equals(s.name, speaker, StringComparison.OrdinalIgnoreCase))
                {
                    s.portrait = portrait;
                    return;
                }
            }
            speakers.Add(new Speaker { name = speaker, portrait = portrait });
        }

        public Conversation Find(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            foreach (var c in conversations)
                if (c != null && c.id == id) return c;
            return null;
        }

        public void SetConversation(string id, IEnumerable<Entry> entries)
        {
            var conversation = Find(id);
            if (conversation == null)
            {
                conversation = new Conversation { id = id };
                conversations.Add(conversation);
            }
            conversation.entries = new List<Entry>(entries);
        }

        public List<DialogueLine> Lines(string id, Func<string, Transform> anchorFor)
        {
            var result = new List<DialogueLine>();
            var conversation = Find(id);
            if (conversation == null) return result;
            foreach (var e in conversation.entries)
                result.Add(new DialogueLine(e.speaker, e.Text, anchorFor != null ? anchorFor(e.speaker) : null));
            return result;
        }
    }
}
