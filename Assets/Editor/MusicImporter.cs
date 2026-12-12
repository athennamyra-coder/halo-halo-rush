using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using HaloHaloRush;
using UnityEditor;
using UnityEngine;

namespace HaloHaloRush.EditorTools
{
    /// <summary>
    /// Tools > Halo Halo Rush > Import Music
    ///
    /// Turns every audio file in Assets/Audio/Music/Playlist into a song on the phone's Music app:
    ///  - one SongData asset per file (Assets/Audio/Music/SongData), title/artist from the file name
    ///    "Artist - Title" (no " - ": file name = title, "Unknown Artist"), unless SongInfo.txt names it;
    ///    album art = an image with the same name next to the song (e.g. "Multo.mp3" + "Multo.png");
    ///  - fills Assets/Audio/Music/MainPlaylist.asset (no duplicates; songs whose file was deleted are removed);
    ///  - writes Assets/Audio/Music/MusicCredits.txt (Title – Artist – Source/License);
    ///  - checks the import settings of every music file and links the theme / playlist to the game;
    ///  - shows a summary: added / updated / removed.
    /// Run it again whenever songs are added, renamed or deleted.
    /// </summary>
    public static class MusicImporter
    {
        public const string Root = "Assets/Audio/Music";
        public const string PlaylistFolder = Root + "/Playlist";
        public const string ThemeFolder = Root + "/Theme";
        public const string SongDataFolder = Root + "/SongData";
        public const string PlaylistPath = Root + "/MainPlaylist.asset";
        public const string CreditsPath = Root + "/MusicCredits.txt";
        public const string SongInfoPath = Root + "/SongInfo.txt";
        const string MusicManagerPrefab = "Assets/HaloHalo/Resources/MusicManager.prefab";
        const string PhoneSystemPrefab = "Assets/HaloHalo/Resources/PhoneSystem.prefab";

        static readonly string[] AudioExtensions = { ".mp3", ".ogg", ".wav", ".aif", ".aiff", ".flac" };
        static readonly string[] ImageExtensions = { ".png", ".jpg", ".jpeg" };

        public class Result
        {
            public int added, updated, removed, settingsFixed;
            public readonly List<string> notes = new List<string>();

            public string Summary()
            {
                var sb = new StringBuilder();
                sb.AppendLine("Added: " + added + "   Updated: " + updated + "   Removed: " + removed);
                if (settingsFixed > 0) sb.AppendLine("Import settings fixed on " + settingsFixed + " file(s).");
                foreach (string note in notes) sb.AppendLine(note);
                return sb.ToString().TrimEnd();
            }
        }

        /// <summary>One "match words | Title | Artist | Source/License" line of SongInfo.txt.</summary>
        public class SongInfo
        {
            public string match, title, artist, source;
            public int order;
        }

        [MenuItem("Tools/Halo Halo Rush/Import Music", false, 10)]
        static void ImportFromMenu()
        {
            var result = Run();
            EditorUtility.DisplayDialog("Import Music", result.Summary(), "OK");
        }

        [MenuItem("Tools/Halo Halo Rush/Open Music Folder", false, 11)]
        static void OpenFolder()
        {
            EnsureFolder(PlaylistFolder);
            EditorUtility.RevealInFinder(PlaylistFolder);
        }

        /// <summary>Does the whole import without any popup; returns the counts.</summary>
        public static Result Run()
        {
            var result = new Result();
            EnsureFolder(PlaylistFolder);
            EnsureFolder(ThemeFolder);
            EnsureFolder(SongDataFolder);
            AssetDatabase.Refresh();

            result.settingsFixed = MusicImportSettings.FixAll(Root);
            var info = ReadSongInfo();

            var playlist = AssetDatabase.LoadAssetAtPath<Playlist>(PlaylistPath);
            if (!playlist)
            {
                playlist = ScriptableObject.CreateInstance<Playlist>();
                playlist.playlistName = "Kart Radio";
                AssetDatabase.CreateAsset(playlist, PlaylistPath);
            }

            // 1. Songs whose audio file was deleted: drop them from the playlist and delete their SongData.
            int before = playlist.songs.Count;
            playlist.songs.RemoveAll(s => !s || !s.clip);
            var orphans = AssetDatabase.FindAssets("t:SongData", new[] { SongDataFolder })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(p => { var s = AssetDatabase.LoadAssetAtPath<SongData>(p); return s && !s.clip; })
                .ToList();
            foreach (string path in orphans) AssetDatabase.MoveAssetToTrash(path);
            result.removed = Mathf.Max(before - playlist.songs.Count, orphans.Count);

            // 2. Every audio file in Playlist/ gets one SongData (matched by its clip, so renaming the file keeps it).
            var byClip = new Dictionary<AudioClip, SongData>();
            foreach (string guid in AssetDatabase.FindAssets("t:SongData", new[] { SongDataFolder }))
            {
                var song = AssetDatabase.LoadAssetAtPath<SongData>(AssetDatabase.GUIDToAssetPath(guid));
                if (song && song.clip && !byClip.ContainsKey(song.clip)) byClip.Add(song.clip, song);
            }
            var newSongs = new List<(SongData song, int order)>();
            foreach (string audioPath in AudioFiles(PlaylistFolder))
            {
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(audioPath);
                if (!clip)
                {
                    result.notes.Add("Could not load " + Path.GetFileName(audioPath) + " (not a valid audio file?)");
                    continue;
                }
                string fileName = Path.GetFileNameWithoutExtension(audioPath);
                var entry = Match(info, fileName);
                var (title, artist) = entry != null ? (entry.title, entry.artist) : ParseFileName(fileName);
                var art = FindAlbumArt(audioPath);

                if (!byClip.TryGetValue(clip, out var data))
                {
                    data = ScriptableObject.CreateInstance<SongData>();
                    data.clip = clip;
                    data.title = title;
                    data.artist = artist;
                    data.albumArt = art;
                    AssetDatabase.CreateAsset(data, AssetDatabase.GenerateUniqueAssetPath(SongDataFolder + "/" + SafeFileName(title) + ".asset"));
                    byClip.Add(clip, data);
                    newSongs.Add((data, entry != null ? entry.order : 1000));
                    result.added++;
                    continue;
                }
                if (data.title != title || data.artist != artist || data.albumArt != art)
                {
                    data.title = title;
                    data.artist = artist;
                    data.albumArt = art;
                    EditorUtility.SetDirty(data);
                    result.updated++;
                }
                if (!playlist.songs.Contains(data))
                {
                    newSongs.Add((data, entry != null ? entry.order : 1000));
                    result.added++;
                }
            }

            // 3. New songs go to the end, in SongInfo.txt order, then A-Z. Duplicates are skipped.
            foreach (var (song, _) in newSongs.OrderBy(n => n.order).ThenBy(n => n.song.title))
                if (!playlist.songs.Contains(song)) playlist.songs.Add(song);
            var seen = new HashSet<SongData>();
            playlist.songs.RemoveAll(s => !seen.Add(s));
            EditorUtility.SetDirty(playlist);

            var theme = AudioFiles(ThemeFolder).Select(AssetDatabase.LoadAssetAtPath<AudioClip>).FirstOrDefault(c => c);
            if (!theme) result.notes.Add("No theme found in " + ThemeFolder + ".");
            WriteCredits(playlist, theme, info);
            LinkMusicManager(theme, result);
            LinkPhonePlaylist(playlist, result);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            result.notes.Add("Playlist now has " + playlist.songs.Count + " song(s). Credits: " + CreditsPath);
            Debug.Log("[Music] Import Music\n" + result.Summary());
            return result;
        }

        // ---------- Credits ----------

        static void WriteCredits(Playlist playlist, AudioClip theme, List<SongInfo> info)
        {
            var sb = new StringBuilder();
            sb.AppendLine("HALO-HALO RUSH: FIESTA RUN – MUSIC CREDITS");
            sb.AppendLine("Written by Tools > Halo Halo Rush > Import Music. Fill in the blanks (___) in SongInfo.txt,");
            sb.AppendLine("then run Import Music again (this file is rewritten each time).");
            sb.AppendLine();
            sb.AppendLine("MAIN THEME");
            if (theme)
            {
                var entry = Match(info, theme.name);
                var (title, artist) = entry != null ? (entry.title, entry.artist) : ParseFileName(theme.name);
                sb.AppendLine(Line(title, artist, entry));
            }
            sb.AppendLine();
            sb.AppendLine("PHONE PLAYLIST (Kart Radio)");
            foreach (var song in playlist.songs)
            {
                if (!song || !song.clip) continue;
                var entry = Match(info, Path.GetFileNameWithoutExtension(AssetDatabase.GetAssetPath(song.clip)));
                sb.AppendLine(Line(song.DisplayTitle, song.DisplayArtist, entry));
            }
            File.WriteAllText(CreditsPath, sb.ToString(), new UTF8Encoding(false));
            AssetDatabase.ImportAsset(CreditsPath);
        }

        static string Line(string title, string artist, SongInfo entry)
        {
            string source = entry != null && !string.IsNullOrEmpty(entry.source) ? entry.source : "___";
            return title + " – " + (string.IsNullOrEmpty(artist) ? "Unknown Artist" : artist) + " – Source/License: " + source;
        }

        // ---------- Linking ----------

        /// <summary>Creates Resources/MusicManager.prefab if needed and gives it the theme and the Music mixer group.</summary>
        static void LinkMusicManager(AudioClip theme, Result result)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(MusicManagerPrefab);
            if (!prefab)
            {
                var go = new GameObject("MusicManager");
                go.AddComponent<MusicManager>();
                prefab = PrefabUtility.SaveAsPrefabAsset(go, MusicManagerPrefab);
                Object.DestroyImmediate(go);
                result.notes.Add("Created " + MusicManagerPrefab + ".");
            }
            var manager = prefab.GetComponent<MusicManager>();
            bool changed = false;
            if (theme && !manager.theme)
            {
                manager.theme = theme;
                changed = true;
            }
            var phonePrefab = AssetDatabase.LoadAssetAtPath<PhoneSystem>(PhoneSystemPrefab);
            if (!manager.musicGroup && phonePrefab && phonePrefab.musicGroup)
            {
                manager.musicGroup = phonePrefab.musicGroup;
                manager.mixer = phonePrefab.mixer;
                manager.volumeParameter = phonePrefab.musicVolumeParameter;
                changed = true;
            }
            if (!changed) return;
            EditorUtility.SetDirty(prefab);
            PrefabUtility.SavePrefabAsset(prefab);
        }

        /// <summary>Points the phone's MusicPlayer at MainPlaylist when it has no playlist yet.</summary>
        static void LinkPhonePlaylist(Playlist playlist, Result result)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PhoneSystemPrefab);
            var player = prefab ? prefab.GetComponent<MusicPlayer>() : null;
            if (!player || player.playlist) return;
            player.playlist = playlist;
            EditorUtility.SetDirty(prefab);
            PrefabUtility.SavePrefabAsset(prefab);
            result.notes.Add("The phone's Music app now uses MainPlaylist.");
        }

        // ---------- SongInfo.txt ----------

        /// <summary>Reads "match words | Title | Artist | Source/License" lines; lines starting with # are comments.</summary>
        public static List<SongInfo> ReadSongInfo()
        {
            var list = new List<SongInfo>();
            if (!File.Exists(SongInfoPath)) return list;
            foreach (string raw in File.ReadAllLines(SongInfoPath))
            {
                string line = raw.Trim();
                if (line.Length == 0 || line.StartsWith("#")) continue;
                var parts = line.Split('|').Select(p => p.Trim()).ToArray();
                if (parts.Length < 3 || Normalize(parts[0]).Length == 0) continue;
                list.Add(new SongInfo
                {
                    match = Normalize(parts[0]),
                    title = parts[1],
                    artist = parts[2],
                    source = parts.Length > 3 ? string.Join(" | ", parts.Skip(3)) : "",
                    order = list.Count
                });
            }
            return list;
        }

        /// <summary>The SongInfo line whose match words appear in the file name (longest match wins), or null.</summary>
        public static SongInfo Match(List<SongInfo> list, string fileName)
        {
            string name = Normalize(fileName);
            SongInfo best = null;
            foreach (var entry in list)
                if (name.Contains(entry.match) && (best == null || entry.match.Length > best.match.Length)) best = entry;
            return best;
        }

        /// <summary>Lower-case letters and digits only, so "Pag-ibig ng Ikaw" and "pag ibig_ng ikaw" compare equal.</summary>
        static string Normalize(string text)
        {
            var sb = new StringBuilder(text.Length);
            foreach (char c in text.ToLowerInvariant())
                if (char.IsLetterOrDigit(c)) sb.Append(c);
            return sb.ToString();
        }

        // ---------- File name -> title / artist ----------

        static readonly Regex Bitrate = new Regex(@"[\(\[]\s*\d+\s*kbps\s*[\)\]]|\b\d+\s*kbps\b", RegexOptions.IgnoreCase);
        static readonly Regex JunkBrackets = new Regex(@"[\(\[][^\)\]]*\b(official|lyrics?|audio|video|visuali[sz]er|full\s*hd|hd|4k|mv|m/v)\b[^\)\]]*[\)\]]", RegexOptions.IgnoreCase);
        static readonly Regex JunkTail = new Regex(@"\s+(official\s+)?(music\s+|lyric\s+)?(video|audio|lyrics?)\s*$", RegexOptions.IgnoreCase);
        static readonly Regex Symbols = new Regex(@"[\p{So}\p{Cs}]");
        static readonly Regex Spaces = new Regex(@"\s{2,}");

        /// <summary>
        /// "Artist - Title" -> (Title, Artist). Tidies download junk first ("(Official Lyric Video)", "[ Full HD ]",
        /// bitrates, emoji). No " - " in the name: the whole name is the title and the artist is "Unknown Artist".
        /// </summary>
        public static (string title, string artist) ParseFileName(string fileName)
        {
            string text = fileName.Replace('_', ' ');
            text = Bitrate.Replace(text, "");
            text = JunkBrackets.Replace(text, "");
            int bar = text.IndexOf('|');
            if (bar > 0) text = text.Substring(0, bar);
            text = Symbols.Replace(text, "");
            text = JunkTail.Replace(text.Trim(), "");
            text = Spaces.Replace(text, " ").Trim(' ', '-', '–', '—');

            var parts = Regex.Split(text, @"\s+[-–—]\s+");
            if (parts.Length >= 2)
            {
                string artist = parts[0].Trim();
                string title = string.Join(" - ", parts.Skip(1)).Trim();
                if (artist.Length > 0 && title.Length > 0) return (title, artist);
            }
            return (text.Length > 0 ? text : fileName, "Unknown Artist");
        }

        // ---------- Helpers ----------

        static IEnumerable<string> AudioFiles(string folder)
        {
            if (!Directory.Exists(folder)) return Enumerable.Empty<string>();
            return Directory.GetFiles(folder)
                .Where(f => AudioExtensions.Contains(Path.GetExtension(f).ToLowerInvariant()))
                .Select(f => f.Replace('\\', '/'))
                .OrderBy(f => f, System.StringComparer.OrdinalIgnoreCase);
        }

        /// <summary>An image with the same name as the song becomes its album art (imported as a Sprite).</summary>
        static Sprite FindAlbumArt(string audioPath)
        {
            string stem = audioPath.Substring(0, audioPath.Length - Path.GetExtension(audioPath).Length);
            foreach (string ext in ImageExtensions)
            {
                string imagePath = stem + ext;
                if (!File.Exists(imagePath)) continue;
                var importer = AssetImporter.GetAtPath(imagePath) as TextureImporter;
                if (importer && importer.textureType != TextureImporterType.Sprite)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    importer.spriteImportMode = SpriteImportMode.Single;
                    importer.SaveAndReimport();
                }
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(imagePath);
                if (sprite) return sprite;
            }
            return null;
        }

        static string SafeFileName(string text)
        {
            foreach (char c in Path.GetInvalidFileNameChars()) text = text.Replace(c.ToString(), "");
            text = text.Trim(' ', '.', '-');
            if (text.Length > 60) text = text.Substring(0, 60).Trim();
            return text.Length > 0 ? text : "Song";
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int slash = path.LastIndexOf('/');
            string parent = path.Substring(0, slash);
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, path.Substring(slash + 1));
        }
    }

    /// <summary>
    /// Import settings for every music file under Assets/Audio/Music (theme + playlist):
    /// Load Type Streaming, Compression Vorbis, Quality 70, Load In Background on, Preload Audio Data off.
    /// Applied automatically when a file is first imported; Import Music re-checks all of them.
    /// Images next to the songs are imported as Sprites (album art).
    /// </summary>
    public class MusicImportSettings : AssetPostprocessor
    {
        const float Quality = 0.7f;

        void OnPreprocessAudio()
        {
            if (!InMusicFolder(assetPath)) return;
            var importer = (AudioImporter)assetImporter;
            if (importer.importSettingsMissing) Apply(importer);
        }

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(MusicImporter.PlaylistFolder + "/", System.StringComparison.OrdinalIgnoreCase)) return;
            var importer = (TextureImporter)assetImporter;
            if (!importer.importSettingsMissing) return;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.maxTextureSize = 512;
        }

        static bool InMusicFolder(string path)
        {
            return path.StartsWith(MusicImporter.Root + "/", System.StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>Sets the required settings; returns true if anything changed.</summary>
        public static bool Apply(AudioImporter importer)
        {
            var settings = importer.defaultSampleSettings;
            bool changed = settings.loadType != AudioClipLoadType.Streaming
                || settings.compressionFormat != AudioCompressionFormat.Vorbis
                || Mathf.Abs(settings.quality - Quality) > 0.001f
                || settings.preloadAudioData
                || !importer.loadInBackground;
            settings.loadType = AudioClipLoadType.Streaming;
            settings.compressionFormat = AudioCompressionFormat.Vorbis;
            settings.quality = Quality;
            settings.preloadAudioData = false;
            importer.defaultSampleSettings = settings;
            importer.loadInBackground = true;
            return changed;
        }

        /// <summary>Checks every audio file under the folder and reimports the ones with other settings.</summary>
        public static int FixAll(string folder)
        {
            int fixedCount = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { folder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!(AssetImporter.GetAtPath(path) is AudioImporter importer)) continue;
                if (!Apply(importer)) continue;
                importer.SaveAndReimport();
                fixedCount++;
            }
            return fixedCount;
        }
    }
}
