using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using RaceReaper.Core;
using UnityEngine;

namespace RaceReaper.Phone
{
    [Serializable]
    public class MessageChoice
    {
        public string text;
        public int affection;      // change in relationship
        public string next;        // node id
    }

    [Serializable]
    public class MessageNode
    {
        public string id;
        public string from = "Nyx";
        public string[] lines;                 // incoming messages, shown one by one
        public MessageChoice[] choices;        // empty = no reply needed
        public int minReputation;              // unlock conditions
        public int minAffection = -999;
        public string requiresBossDefeated;    // boss id, optional
        public string requiresRaceWon;         // race id, optional
        public bool romance;                   // marks romance-path messages
    }

    [Serializable]
    public class Conversation { public string contact; public MessageNode[] nodes; }

    /// <summary>
    /// Phone messenger with an original contact (R9). Conversations are JSON in StreamingAssets/Messages.
    /// New messages arrive when their conditions are met (reputation, races, bosses, affection).
    /// Reply choices change affection; high affection opens romance nodes.
    /// P opens the phone, 1-3 pick a reply.
    /// </summary>
    public class MessengerSystem : MonoBehaviour
    {
        public float checkInterval = 5f;
        public AudioSource notificationSound;

        public bool PhoneOpen { get; private set; }
        public MessageNode Pending { get; private set; }
        public int UnreadCount => Pending != null ? 1 : 0;

        readonly List<Conversation> _conversations = new List<Conversation>();
        float _timer;

        void Start()
        {
            string dir = Path.Combine(Application.streamingAssetsPath, "Messages");
            if (!Directory.Exists(dir)) return;
            foreach (var f in Directory.GetFiles(dir, "*.json"))
            {
                try { _conversations.Add(JsonUtility.FromJson<Conversation>(File.ReadAllText(f))); }
                catch (Exception e) { Debug.LogWarning($"Bad conversation file {f}: {e.Message}"); }
            }
        }

        void Update()
        {
            if (InputReader.PhonePressed) PhoneOpen = !PhoneOpen;

            _timer += Time.unscaledDeltaTime;
            if (Pending == null && _timer >= checkInterval)
            {
                _timer = 0f;
                Pending = FindNextAvailable();
                if (Pending != null && notificationSound) notificationSound.Play();
            }

            if (!PhoneOpen || Pending == null) return;
            int pick = InputReader.ChoicePressed;
            if (Pending.choices == null || Pending.choices.Length == 0)
            {
                if (pick >= 0 || InputReader.InteractPressed) Complete(Pending, null);
            }
            else if (pick >= 0 && pick < Pending.choices.Length) Complete(Pending, Pending.choices[pick]);
        }

        MessageNode FindNextAvailable()
        {
            var p = PlayerProfile.Data;
            foreach (var conv in _conversations)
                foreach (var n in conv.nodes)
                {
                    if (p.messageNodesDone.Contains(n.id)) continue;
                    if (p.reputation < n.minReputation || p.affection < n.minAffection) continue;
                    if (!string.IsNullOrEmpty(n.requiresRaceWon) && !p.completedRaces.Contains(n.requiresRaceWon)) continue;
                    if (!string.IsNullOrEmpty(n.requiresBossDefeated) && !p.completedRaces.Contains("boss_defeated_" + n.requiresBossDefeated)) continue;
                    if (!IsReachable(conv, n)) continue;
                    return n;
                }
            return null;
        }

        // A node is reachable if no other node points to it, or a done node chose it.
        bool IsReachable(Conversation conv, MessageNode n)
        {
            var parents = conv.nodes.Where(x => x.choices != null && x.choices.Any(c => c.next == n.id)).ToArray();
            if (parents.Length == 0) return true;
            return PlayerProfile.Data.messageLog.Contains("choice:" + n.id);
        }

        void Complete(MessageNode n, MessageChoice choice)
        {
            var p = PlayerProfile.Data;
            p.messageNodesDone.Add(n.id);
            foreach (var l in n.lines) p.messageLog.Add($"{n.from}: {l}");
            if (choice != null)
            {
                p.affection += choice.affection;
                p.messageLog.Add($"You: {choice.text}");
                if (!string.IsNullOrEmpty(choice.next)) p.messageLog.Add("choice:" + choice.next);
                // Mark sibling branches as done so only the chosen path continues.
                foreach (var other in n.choices.Where(c => c != choice && !string.IsNullOrEmpty(c.next)))
                    if (!p.messageNodesDone.Contains(other.next)) p.messageNodesDone.Add(other.next);
            }
            PlayerProfile.Save();
            Pending = null;
            _timer = checkInterval - 1.5f;
        }

        void OnGUI()
        {
            if (!PhoneOpen)
            {
                if (Pending != null) GUI.Label(new Rect(Screen.width - 220, Screen.height - 150, 200, 30), $"[P] New message: {Pending.from}");
                return;
            }
            float w = 360, h = 560;
            var r = new Rect(Screen.width - w - 30, Screen.height - h - 30, w, h);
            GUI.Box(r, "PHONE");
            GUILayout.BeginArea(new Rect(r.x + 12, r.y + 30, w - 24, h - 40));
            var log = PlayerProfile.Data.messageLog.Where(l => !l.StartsWith("choice:")).Reverse().Take(8).Reverse();
            foreach (var l in log) GUILayout.Label(l);
            if (Pending != null)
            {
                GUILayout.Space(10);
                foreach (var l in Pending.lines) GUILayout.Label($"{Pending.from}: {l}");
                if (Pending.choices != null)
                    for (int i = 0; i < Pending.choices.Length; i++) GUILayout.Label($"[{i + 1}] {Pending.choices[i].text}");
                else GUILayout.Label("[F] OK");
            }
            GUILayout.EndArea();
        }
    }
}
