using System.Collections.Generic;
using UnityEngine;

namespace HaloHaloRush
{
    /// <summary>The list of songs the phone plays to the kart. Add or reorder SongData assets in the Inspector.</summary>
    [CreateAssetMenu(menuName = "Halo-Halo Rush/Phone/Playlist", fileName = "Playlist")]
    public class Playlist : ScriptableObject
    {
        public string playlistName = "Kart Radio";
        public List<SongData> songs = new List<SongData>();

        /// <summary>Songs that actually have an AudioClip (empty slots are skipped).</summary>
        public List<SongData> Playable()
        {
            var list = new List<SongData>();
            foreach (var s in songs)
                if (s && s.clip) list.Add(s);
            return list;
        }
    }
}
