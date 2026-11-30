using System;
using System.IO;
using UnityEngine;

namespace RaceReaper.Races
{
    /// <summary>Boss intro/outro captions loaded from StreamingAssets/Story/bosses.json (editable without code).</summary>
    public static class BossStory
    {
        [Serializable] public class Entry { public string bossId; public string rank, epithet, bio, ride; public string[] intro; public string[] outro; }
        [Serializable] class File { public Entry[] bosses; }

        static File _data;

        public static Entry Get(string bossId)
        {
            if (_data == null)
            {
                string path = Path.Combine(Application.streamingAssetsPath, "Story", "bosses.json");
                _data = System.IO.File.Exists(path) ? JsonUtility.FromJson<File>(System.IO.File.ReadAllText(path)) : new File();
            }
            return _data.bosses == null ? null : Array.Find(_data.bosses, e => e.bossId == bossId);
        }
    }
}
