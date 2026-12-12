using UnityEngine;

namespace HaloHaloRush
{
    /// <summary>
    /// One song for the phone's Music app. Create with Assets > Create > Halo-Halo Rush > Phone > Song,
    /// drop in the AudioClip, type the title and artist, and add it to a Playlist.
    /// </summary>
    [CreateAssetMenu(menuName = "Halo-Halo Rush/Phone/Song", fileName = "Song")]
    public class SongData : ScriptableObject
    {
        public AudioClip clip;
        public string title;
        public string artist;
        [Tooltip("Optional square image. When empty, a coloured square with a music note is drawn.")]
        public Sprite albumArt;

        /// <summary>Title shown in the UI; falls back to the clip name.</summary>
        public string DisplayTitle => !string.IsNullOrEmpty(title) ? title : clip ? clip.name : name;

        public string DisplayArtist => !string.IsNullOrEmpty(artist) ? artist : "Unknown artist";

        /// <summary>Length in seconds (0 when no clip is assigned).</summary>
        public float Duration => clip ? clip.length : 0f;

        /// <summary>Stable colour for the placeholder album art, picked from the title.</summary>
        public Color PlaceholderColor
        {
            get
            {
                string key = DisplayTitle;
                int hash = 17;
                foreach (char c in key) hash = hash * 31 + c;
                float hue = Mathf.Abs(hash % 360) / 360f;
                return Color.HSVToRGB(hue, 0.55f, 0.92f);
            }
        }
    }
}
