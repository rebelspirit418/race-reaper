using RaceReaper.Core;
using RaceReaper.Heat;
using RaceReaper.Vehicle;
using UnityEngine;

namespace RaceReaper.Races
{
    /// <summary>
    /// Race event marker in the open city (R3: no closed tracks). Drive into the glowing zone and press F.
    /// Starts only when not in a pursuit. Rivals must be exactly GameRules.OpponentsPerRace.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class RaceStarter : MonoBehaviour
    {
        public RaceManager race;
        public string title = "Street Sprint";
        public int entryFee = 250;
        public bool showPrompt = true;

        CarController _playerCarInZone;

        void Reset() => GetComponent<Collider>().isTrigger = true;

        void OnValidate()
        {
            if (race && race.rivals != null && race.rivals.Length != GameRules.OpponentsPerRace)
                Debug.LogWarning($"{name}: races must have exactly {GameRules.OpponentsPerRace} rivals.");
        }

        void OnTriggerEnter(Collider other)
        {
            var car = other.GetComponentInParent<CarController>();
            if (car && car.playerControlled) _playerCarInZone = car;
        }

        void OnTriggerExit(Collider other)
        {
            var car = other.GetComponentInParent<CarController>();
            if (car && car == _playerCarInZone) _playerCarInZone = null;
        }

        void Update()
        {
            if (!_playerCarInZone || !race || race.Running) return;
            if (UI.CutscenePlayer.Instance && UI.CutscenePlayer.Instance.Playing) return;
            if (HeatSystem.Instance && HeatSystem.Instance.InPursuit) return;
            if (!InputReader.InteractPressed) return;
            var career = CareerManager.Instance;
            var boss = career ? career.BossForRace(race.raceId) : null;
            if (boss != null && !career.CanChallenge(boss)) return;
            if (!PlayerProfile.TrySpend(entryFee)) return;
            foreach (var r in race.rivals)
            {
                var ai = r ? r.GetComponent<RivalAI>() : null;
                if (ai) ai.player = _playerCarInZone.transform;
            }
            var car = _playerCarInZone;
            if (boss != null && StoryDirector.Instance) StoryDirector.Instance.PlayBossIntro(boss, race, car.transform, () => race.StartRace(car));
            else race.StartRace(car);
        }

        void OnGUI()
        {
            if (!showPrompt || !_playerCarInZone || !race || race.Running) return;
            bool hot = HeatSystem.Instance && HeatSystem.Instance.InPursuit;
            var career = CareerManager.Instance;
            var boss = career ? career.BossForRace(race.raceId) : null;
            string locked = boss != null ? career.LockReason(boss) : null;
            string text = hot ? $"{title}: lose the cops first"
                : locked != null ? $"BOSS {boss.displayName}: {locked}"
                : boss != null ? $"[F] BOSS {boss.displayName}: \"{boss.taunt}\"  -  vs {GameRules.OpponentsPerRace}"
                : $"[F] {title}  -  entry ${entryFee}  -  vs {GameRules.OpponentsPerRace} rivals";
            GUI.Label(new Rect(Screen.width / 2f - 300, Screen.height * 0.78f, 600, 30), text);
        }
    }
}
