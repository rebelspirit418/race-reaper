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

        // ---------- mid-2000s slider phone ----------

        GUIStyle _bubble, _meta;

        void OnGUI()
        {
            UI.UiState.EnsureStyles();
            float sh = Screen.height, k = sh / 1080f;
            if (_bubble == null)
            {
                _bubble = new GUIStyle(UI.UiState.Text) { wordWrap = true, padding = new RectOffset(12, 12, 8, 8) };
                _meta = new GUIStyle(UI.UiState.Small);
            }
            _bubble.fontSize = Mathf.RoundToInt(19 * k);
            _meta.fontSize = Mathf.RoundToInt(16 * k);

            if (!PhoneOpen)
            {
                if (Pending == null) return;
                // Toast: envelope + sender, blinking edge.
                var t = new Rect(Screen.width - 380 * k, sh - 210 * k, 350 * k, 60 * k);
                UI.UiState.Fill(t, new Color(0.03f, 0.02f, 0.05f, 0.9f));
                bool blink = Mathf.Repeat(Time.unscaledTime * 2f, 1f) < 0.5f;
                UI.UiState.Fill(new Rect(t.x, t.y, 6 * k, t.height), blink ? UI.UiState.Accent : UI.UiState.Accent * 0.5f);
                UI.UiState.Fill(new Rect(t.x + 20 * k, t.y + 17 * k, 34 * k, 24 * k), UI.UiState.Ink);
                UI.UiState.Fill(new Rect(t.x + 23 * k, t.y + 20 * k, 28 * k, 3 * k), UI.UiState.Accent);
                UI.UiState.Shadowed(new Rect(t.x + 70 * k, t.y + 6 * k, 280 * k, 26 * k), $"NEW MESSAGE  ·  {Pending.from.ToUpperInvariant()}", _meta, Color.white);
                UI.UiState.Shadowed(new Rect(t.x + 70 * k, t.y + 30 * k, 280 * k, 26 * k), "[P] OPEN PHONE", _meta, UI.UiState.Accent);
                return;
            }

            // Body and screen.
            float w = 420 * k, h = 760 * k;
            var body = new Rect(Screen.width - w - 40 * k, sh - h - 30 * k, w, h);
            UI.UiState.Fill(body, new Color(0.06f, 0.06f, 0.07f, 0.97f));
            UI.UiState.Fill(new Rect(body.x, body.y, body.width, 4 * k), new Color(0.3f, 0.3f, 0.34f));
            UI.UiState.Fill(new Rect(body.center.x - 40 * k, body.y + 16 * k, 80 * k, 6 * k), new Color(0.18f, 0.18f, 0.2f));   // speaker
            var screen = new Rect(body.x + 18 * k, body.y + 40 * k, w - 36 * k, h - 130 * k);
            UI.UiState.Fill(screen, new Color(0.02f, 0.015f, 0.04f));

            // Header: contact, relationship meter.
            var head = new Rect(screen.x, screen.y, screen.width, 54 * k);
            UI.UiState.Fill(head, new Color(UI.UiState.Accent.r * 0.3f, UI.UiState.Accent.g * 0.3f, UI.UiState.Accent.b * 0.3f));
            UI.UiState.Title.fontSize = Mathf.RoundToInt(26 * k);
            GUI.Label(new Rect(head.x + 14 * k, head.y + 6 * k, 200 * k, 40 * k), "NYX", UI.UiState.Title);
            int aff = Mathf.Clamp(PlayerProfile.Data.affection, 0, 20);
            for (int i = 0; i < 10; i++)
                UI.UiState.Fill(new Rect(head.xMax - (14 + (10 - i) * 13) * k, head.y + 22 * k, 9 * k, 9 * k), i < aff / 2 ? new Color(1f, 0.3f, 0.6f) : new Color(1f, 1f, 1f, 0.12f));

            // Conversation, newest at the bottom.
            var area = new Rect(screen.x + 10 * k, head.yMax + 10 * k, screen.width - 20 * k, screen.height - head.height - 20 * k);
            var lines = new List<(bool me, string text)>();
            foreach (var l in PlayerProfile.Data.messageLog)
            {
                if (l.StartsWith("choice:")) continue;
                bool me = l.StartsWith("You: ");
                int c = l.IndexOf(": ", StringComparison.Ordinal);
                lines.Add((me, c >= 0 ? l.Substring(c + 2) : l));
            }
            if (Pending != null) foreach (var l in Pending.lines) lines.Add((false, l));
            float choicesH = Pending != null ? ((Pending.choices?.Length ?? 0) == 0 ? 1 : Pending.choices.Length) * 44 * k + 10 * k : 0f;
            float y = area.yMax - choicesH;
            float maxW = area.width * 0.78f;
            for (int i = lines.Count - 1; i >= 0 && y > area.y + 20 * k; i--)
            {
                var (me, text) = lines[i];
                float bh = _bubble.CalcHeight(new GUIContent(text), maxW);
                float bw = Mathf.Min(maxW, _bubble.CalcSize(new GUIContent(text)).x + 4 * k);
                y -= bh + 8 * k;
                if (y < area.y) break;
                var r = new Rect(me ? area.xMax - bw : area.x, y, bw, bh);
                UI.UiState.Fill(r, me ? UI.UiState.Accent * new Color(0.75f, 0.75f, 0.75f, 1f) : new Color(0.16f, 0.13f, 0.22f));
                _bubble.normal.textColor = me ? Color.white : UI.UiState.Ink;
                GUI.Label(r, text, _bubble);
            }

            // Reply options as soft keys.
            if (Pending != null)
            {
                float cy = area.yMax - choicesH + 10 * k;
                UI.UiState.Button.fontSize = Mathf.RoundToInt(18 * k);
                if (Pending.choices == null || Pending.choices.Length == 0)
                {
                    if (GUI.Button(new Rect(area.x, cy, area.width, 38 * k), "[F]  OK", UI.UiState.Button)) Complete(Pending, null);
                }
                else
                    for (int i = 0; i < Pending.choices.Length; i++)
                        if (GUI.Button(new Rect(area.x, cy + i * 44 * k, area.width, 38 * k), $"[{i + 1}]  {Pending.choices[i].text}", UI.UiState.Button))
                            Complete(Pending, Pending.choices[i]);
            }
            // Keypad hint under the screen.
            UI.UiState.Shadowed(new Rect(body.x, body.yMax - 70 * k, body.width, 30 * k), "      [P] CLOSE", _meta, new Color(0.6f, 0.6f, 0.65f));
        }
    }
}
