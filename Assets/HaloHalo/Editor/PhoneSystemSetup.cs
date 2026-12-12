using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;

namespace HaloHaloRush.EditorTools
{
    /// <summary>
    /// One-click setup for the kart-paired phone (menu: Halo-Halo Rush > Phone).
    /// Creates, only when missing, so your own edits are never overwritten:
    ///   Assets/HaloHalo/Phone/Messages/Level1Messages ... Level5Messages (copied from DialogueData)
    ///   Assets/Audio/Music/MainPlaylist (empty; filled by Tools > Halo Halo Rush > Import Music)
    ///   Assets/HaloHalo/Phone/Audio/PhoneAudioMixer (Master > Music / SFX / UI)
    ///   Assets/HaloHalo/Resources/PhoneSystem.prefab with everything assigned
    /// </summary>
    public static class PhoneSystemSetup
    {
        const string Root = "Assets/HaloHalo/Phone";
        const string MessagesFolder = Root + "/Messages";
        const string AudioFolder = Root + "/Audio";
        const string PrefabPath = "Assets/HaloHalo/Resources/PhoneSystem.prefab";
        const string MixerPath = AudioFolder + "/PhoneAudioMixer.mixer";
        const string PlaylistPath = MusicImporter.PlaylistPath;
        const string DingPath = "Assets/Karting/Audio/UI/Notification_Chime.wav";

        static readonly int[] ClockStart = { 450, 615, 760, 920, 1125 };

        [MenuItem("Halo-Halo Rush/Phone/Set Up Phone System", priority = 40)]
        public static void SetUp()
        {
            Folder(MessagesFolder);
            Folder(MusicImporter.Root);
            Folder(AudioFolder);
            var messages = CreateLevelMessages(false);
            var playlist = CreatePlaylist();
            var mixer = CreateMixer();
            CreatePrefab(messages, playlist, mixer);
            AssetDatabase.SaveAssets();
            Debug.Log("[Phone] Setup done: " + messages.Count + " LevelMessages, playlist with " + playlist.songs.Count + " songs, mixer and Resources/PhoneSystem.prefab.");
        }

        [MenuItem("Halo-Halo Rush/Phone/Re-import Level Messages From DialogueData", priority = 41)]
        public static void ReimportMessages()
        {
            if (!EditorUtility.DisplayDialog("Re-import level messages", "Replace the messages in Level1Messages ... Level5Messages with the text from DialogueData? Changes you made to those assets will be lost.", "Replace", "Cancel")) return;
            Folder(MessagesFolder);
            CreateLevelMessages(true);
            AssetDatabase.SaveAssets();
        }

        // ---------- Level messages ----------

        static List<LevelMessages> CreateLevelMessages(bool overwrite)
        {
            var data = AssetDatabase.LoadAssetAtPath<DialogueData>("Assets/HaloHalo/Resources/DialogueData.asset");
            var result = new List<LevelMessages>();
            for (int level = 1; level <= 5; level++)
            {
                string path = MessagesFolder + "/Level" + level + "Messages.asset";
                var asset = AssetDatabase.LoadAssetAtPath<LevelMessages>(path);
                bool created = !asset;
                if (created)
                {
                    asset = ScriptableObject.CreateInstance<LevelMessages>();
                    AssetDatabase.CreateAsset(asset, path);
                }
                if (created || overwrite)
                {
                    asset.levelNumber = level;
                    asset.clockStartMinutes = ClockStart[level - 1];
                    asset.messages = MessagesFor(data, level);
                    EditorUtility.SetDirty(asset);
                }
                result.Add(asset);
            }
            return result;
        }

        static List<MessageData> MessagesFor(DialogueData data, int level)
        {
            var list = new List<MessageData>();
            if (!data) return list;
            string prefix = "Msg_L" + level + "_";
            foreach (var conversation in data.conversations)
            {
                if (conversation == null || conversation.id == null || !conversation.id.StartsWith(prefix, StringComparison.Ordinal)) continue;
                var trigger = TriggerFor(conversation.id.Substring(prefix.Length), level);
                foreach (var entry in conversation.entries)
                {
                    list.Add(new MessageData(entry.speaker, entry.filipino, entry.english)
                    {
                        key = conversation.id,
                        avatar = data.PortraitFor(entry.speaker),
                        trigger = trigger
                    });
                }
            }
            // Level-start lines first so the intro order stays Start, then the Level 1 coin tip.
            list.Sort((a, b) => Rank(a).CompareTo(Rank(b)));
            return list;
        }

        static int Rank(MessageData m)
        {
            if (m.trigger != MessageTriggerType.LevelStart) return 10;
            return m.key.EndsWith("_Start", StringComparison.Ordinal) ? 0 : 1;
        }

        static MessageTriggerType TriggerFor(string suffix, int level)
        {
            switch (suffix)
            {
                case "Start": return MessageTriggerType.LevelStart;
                case "Coins": return level == 1 ? MessageTriggerType.LevelStart : MessageTriggerType.Zone;
                case "Hint": return MessageTriggerType.Zone;
                case "Complete": return MessageTriggerType.LevelComplete;
                default: return MessageTriggerType.Event;
            }
        }

        // ---------- Music ----------

        /// <summary>The phone's playlist: MainPlaylist, filled with the songs in Assets/Audio/Music/Playlist by Import Music.</summary>
        static Playlist CreatePlaylist()
        {
            var playlist = AssetDatabase.LoadAssetAtPath<Playlist>(PlaylistPath);
            if (playlist) return playlist;
            playlist = ScriptableObject.CreateInstance<Playlist>();
            playlist.playlistName = "Kart Radio";
            AssetDatabase.CreateAsset(playlist, PlaylistPath);
            return playlist;
        }

        // ---------- Audio mixer ----------

        /// <summary>Writes a mixer with Master > Music, SFX, UI and exposed MasterVolume / MusicVolume / SFXVolume / UIVolume.</summary>
        static AudioMixer CreateMixer()
        {
            var existing = AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath);
            if (existing) return existing;
            string[] names = { "Music", "SFX", "UI" };
            long[] groupIds = { 24300010, 24300012, 24300014 };
            long[] effectIds = { 24400011, 24400013, 24400015 };
            string masterGroup = Guid(), masterVolume = Guid(), masterPitch = Guid(), masterEffect = Guid(), masterMix = Guid();
            var groupGuid = new string[3];
            var volumeGuid = new string[3];
            var y = new StringBuilder();
            y.Append("%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n");
            y.Append("--- !u!241 &24100000\nAudioMixerController:\n");
            Common(y, 0);
            y.Append("  m_Name: PhoneAudioMixer\n  m_OutputGroup: {fileID: 0}\n  m_MasterGroup: {fileID: 24300002}\n");
            y.Append("  m_Snapshots:\n  - {fileID: 24500006}\n  m_StartSnapshot: {fileID: 24500006}\n");
            y.Append("  m_SuspendThreshold: -80\n  m_EnableSuspend: 1\n  m_UpdateMode: 1\n");
            for (int i = 0; i < 3; i++)
            {
                groupGuid[i] = Guid();
                volumeGuid[i] = Guid();
            }
            y.Append("  m_ExposedParameters:\n");
            y.Append("  - guid: " + masterVolume + "\n    name: MasterVolume\n");
            for (int i = 0; i < 3; i++) y.Append("  - guid: " + volumeGuid[i] + "\n    name: " + names[i] + "Volume\n");
            y.Append("  m_AudioMixerGroupViews:\n  - guids:\n    - " + masterGroup + "\n");
            for (int i = 0; i < 3; i++) y.Append("    - " + groupGuid[i] + "\n");
            y.Append("    name: View\n  m_CurrentViewIndex: 0\n  m_TargetSnapshot: {fileID: 24500006}\n");

            y.Append("--- !u!243 &24300002\nAudioMixerGroupController:\n");
            Common(y, 0);
            y.Append("  m_Name: Master\n  m_AudioMixer: {fileID: 24100000}\n  m_GroupID: " + masterGroup + "\n  m_Children:\n");
            foreach (var id in groupIds) y.Append("  - {fileID: " + id + "}\n");
            GroupTail(y, masterVolume, masterPitch, 24400004, 1);
            Effect(y, 24400004, masterEffect, masterMix);
            for (int i = 0; i < 3; i++)
            {
                y.Append("--- !u!243 &" + groupIds[i] + "\nAudioMixerGroupController:\n");
                Common(y, 0);
                y.Append("  m_Name: " + names[i] + "\n  m_AudioMixer: {fileID: 24100000}\n  m_GroupID: " + groupGuid[i] + "\n  m_Children: []\n");
                GroupTail(y, volumeGuid[i], Guid(), effectIds[i], 2 + i);
                Effect(y, effectIds[i], Guid(), Guid());
            }
            y.Append("--- !u!245 &24500006\nAudioMixerSnapshotController:\n");
            Common(y, 0);
            y.Append("  m_Name: Snapshot\n  m_AudioMixer: {fileID: 24100000}\n  m_SnapshotID: " + Guid() + "\n  m_FloatValues:\n");
            y.Append("    " + masterVolume + ": 0\n");
            for (int i = 0; i < 3; i++) y.Append("    " + volumeGuid[i] + ": 0\n");
            y.Append("  m_TransitionOverrides: {}\n");
            File.WriteAllText(MixerPath, y.ToString());
            AssetDatabase.ImportAsset(MixerPath, ImportAssetOptions.ForceUpdate);
            return AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath);
        }

        static void Common(StringBuilder y, int hideFlags)
        {
            y.Append("  m_ObjectHideFlags: " + hideFlags + "\n  m_CorrespondingSourceObject: {fileID: 0}\n  m_PrefabInstance: {fileID: 0}\n  m_PrefabAsset: {fileID: 0}\n");
        }

        static void GroupTail(StringBuilder y, string volume, string pitch, long effect, int color)
        {
            y.Append("  m_Volume: " + volume + "\n  m_Pitch: " + pitch + "\n  m_Send: 00000000000000000000000000000000\n");
            y.Append("  m_Effects:\n  - {fileID: " + effect + "}\n  m_UserColorIndex: " + color + "\n  m_Mute: 0\n  m_Solo: 0\n  m_BypassEffects: 0\n");
        }

        static void Effect(StringBuilder y, long id, string effectGuid, string mixGuid)
        {
            y.Append("--- !u!244 &" + id + "\nAudioMixerEffectController:\n");
            Common(y, 3);
            y.Append("  m_Name: \n  m_EffectID: " + effectGuid + "\n  m_EffectName: Attenuation\n  m_MixLevel: " + mixGuid + "\n");
            y.Append("  m_Parameters: []\n  m_SendTarget: {fileID: 0}\n  m_EnableWetMix: 0\n  m_Bypass: 0\n");
        }

        static string Guid() => System.Guid.NewGuid().ToString("N");

        // ---------- Prefab ----------

        static void CreatePrefab(List<LevelMessages> messages, Playlist playlist, AudioMixer mixer)
        {
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            var go = existing ? PrefabUtility.LoadPrefabContents(PrefabPath) : new GameObject("PhoneSystem");
            try
            {
                var system = go.GetComponent<PhoneSystem>();
                if (!system) system = go.AddComponent<PhoneSystem>();
                var player = go.GetComponent<MusicPlayer>();
                if (!player) player = go.AddComponent<MusicPlayer>();
                if (!go.GetComponent<MessageService>()) go.AddComponent<MessageService>();
                if (system.levelMessages == null || system.levelMessages.Length == 0 || Array.TrueForAll(system.levelMessages, m => !m)) system.levelMessages = messages.ToArray();
                if (!player.playlist) player.playlist = playlist;
                if (!system.dingClip) system.dingClip = AssetDatabase.LoadAssetAtPath<AudioClip>(DingPath);
                if (mixer && !system.mixer)
                {
                    system.mixer = mixer;
                    system.musicGroup = First(mixer, "Music");
                    system.sfxGroup = First(mixer, "SFX");
                    system.uiGroup = First(mixer, "UI");
                    system.musicVolumeParameter = "MusicVolume";
                }
                PrefabUtility.SaveAsPrefabAsset(go, PrefabPath);
            }
            finally
            {
                if (existing) PrefabUtility.UnloadPrefabContents(go);
                else UnityEngine.Object.DestroyImmediate(go);
            }
        }

        static AudioMixerGroup First(AudioMixer mixer, string name)
        {
            foreach (var group in mixer.FindMatchingGroups(name))
                if (group.name == name) return group;
            return null;
        }

        static void Folder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int slash = path.LastIndexOf('/');
            string parent = path.Substring(0, slash);
            Folder(parent);
            AssetDatabase.CreateFolder(parent, path.Substring(slash + 1));
        }
    }
}
