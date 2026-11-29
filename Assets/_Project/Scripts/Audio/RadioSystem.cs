using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using RaceReaper.Core;
using UnityEngine;
using UnityEngine.Networking;

namespace RaceReaper.Audio
{
    /// <summary>
    /// In-game radio built from the player's own music.
    /// Drop .ogg / .mp3 / .wav files into: [game folder]/Radio  (or Documents/RaceReaper/Radio).
    /// Shuffle, next/previous, and a "pursuit" intensity boost when heat rises.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class RadioSystem : MonoBehaviour
    {
        public bool shuffle = true;
        [Range(0f, 1f)] public float volume = 0.7f;
        [Range(0f, 1f)] public float pursuitVolumeBoost = 0.15f;
        public string NowPlaying { get; private set; }

        readonly List<string> _tracks = new List<string>();
        AudioSource _src;
        int _index = -1;
        bool _loading;
        float _boost;

        static readonly string[] Extensions = { ".ogg", ".mp3", ".wav" };

        void Awake()
        {
            _src = GetComponent<AudioSource>();
            _src.spatialBlend = 0f;
            _src.loop = false;
            GameEvents.HeatTierChanged += OnHeatTier;
        }

        void OnDestroy() => GameEvents.HeatTierChanged -= OnHeatTier;

        void OnHeatTier(int tier) => _boost = tier > 0 ? pursuitVolumeBoost : 0f;

        void Start()
        {
            ScanFolders();
            if (shuffle) Shuffle();
            Next();
        }

        public static IEnumerable<string> RadioFolders()
        {
            yield return Path.Combine(Path.GetDirectoryName(Application.dataPath) ?? ".", "Radio");
            yield return Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.MyDocuments), "RaceReaper", "Radio");
            yield return Path.Combine(Application.streamingAssetsPath, "Radio");
        }

        public void ScanFolders()
        {
            _tracks.Clear();
            foreach (var dir in RadioFolders())
            {
                if (!Directory.Exists(dir)) continue;
                _tracks.AddRange(Directory.GetFiles(dir, "*.*", SearchOption.AllDirectories)
                    .Where(f => Extensions.Contains(Path.GetExtension(f).ToLowerInvariant())));
            }
            if (_tracks.Count == 0) Debug.Log("Radio: no tracks found. Put music files into a 'Radio' folder next to the game.");
        }

        void Shuffle()
        {
            for (int i = _tracks.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (_tracks[i], _tracks[j]) = (_tracks[j], _tracks[i]);
            }
        }

        void Update()
        {
            _src.volume = Mathf.Lerp(_src.volume, volume + _boost, 2f * Time.unscaledDeltaTime);
            if (_tracks.Count == 0 || _loading) return;
            if (!_src.isPlaying && Application.isFocused) Next();
        }

        public void Next() { if (_tracks.Count > 0) Play((_index + 1) % _tracks.Count); }
        public void Previous() { if (_tracks.Count > 0) Play((_index - 1 + _tracks.Count) % _tracks.Count); }

        void Play(int i)
        {
            _index = i;
            StartCoroutine(Load(_tracks[i]));
        }

        IEnumerator Load(string path)
        {
            _loading = true;
            AudioType type = Path.GetExtension(path).ToLowerInvariant() switch
            {
                ".mp3" => AudioType.MPEG,
                ".wav" => AudioType.WAV,
                _ => AudioType.OGGVORBIS
            };
            using (var req = UnityWebRequestMultimedia.GetAudioClip("file://" + path, type))
            {
                ((DownloadHandlerAudioClip)req.downloadHandler).streamAudio = true;
                yield return req.SendWebRequest();
                if (req.result == UnityWebRequest.Result.Success)
                {
                    var clip = DownloadHandlerAudioClip.GetContent(req);
                    clip.name = Path.GetFileNameWithoutExtension(path);
                    if (_src.clip) Destroy(_src.clip);
                    _src.clip = clip;
                    _src.Play();
                    NowPlaying = clip.name;
                }
                else Debug.LogWarning($"Radio: failed to load {path}: {req.error}");
            }
            _loading = false;
        }
    }
}
