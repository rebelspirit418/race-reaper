using System.Collections.Generic;
using System.Linq;
using RaceReaper.Core;
using RaceReaper.Vehicle;
using UnityEngine;

namespace RaceReaper.Races
{
    public enum RaceType { Circuit, Sprint, Drift, Duel }

    /// <summary>
    /// Runs one race: countdown, checkpoint order, laps, positions, drift scoring, rewards.
    /// Checkpoints are child objects with RaceCheckpoint, in order.
    /// </summary>
    public class RaceManager : MonoBehaviour
    {
        public string raceId = "harbor_sprint_01";
        public RaceType type = RaceType.Sprint;
        public int laps = 1;
        public RaceCheckpoint[] checkpoints;
        public Transform[] gridSlots;
        public CarController[] rivals;
        public int[] moneyByPosition = { 3000, 1500, 750 };
        public int reputationForWin = 200;
        public float countdown = 3f;

        public bool Running { get; private set; }
        public float CountdownLeft { get; private set; }
        public float RaceTime { get; private set; }
        public int PlayerPosition { get; private set; }
        public float DriftScore { get; private set; }

        class Racer { public CarController car; public int nextCp; public int lap; public bool finished; public float finishTime; public bool isPlayer; }
        readonly List<Racer> _racers = new List<Racer>();
        readonly List<Racer> _finishOrder = new List<Racer>();

        void Awake()
        {
            if (checkpoints == null || checkpoints.Length == 0)
                checkpoints = GetComponentsInChildren<RaceCheckpoint>();
            for (int i = 0; i < checkpoints.Length; i++) { checkpoints[i].race = this; checkpoints[i].index = i; }
        }

        public void StartRace(CarController player)
        {
            _racers.Clear(); _finishOrder.Clear();
            _racers.Add(new Racer { car = player, isPlayer = true });
            foreach (var r in rivals.Where(r => r)) _racers.Add(new Racer { car = r });

            for (int i = 0; i < _racers.Count && i < gridSlots.Length; i++)
            {
                var rb = _racers[i].car.Body;
                rb.linearVelocity = Vector3.zero; rb.angularVelocity = Vector3.zero;
                rb.position = gridSlots[i].position; rb.rotation = gridSlots[i].rotation;
                var ai = _racers[i].car.GetComponent<RivalAI>();
                if (ai) ai.SetRoute(checkpoints.Select(c => c.transform).ToArray(), type == RaceType.Circuit);
            }

            CountdownLeft = countdown;
            RaceTime = 0f; DriftScore = 0f;
            Running = true;
            SetFrozen(true);
        }

        void SetFrozen(bool frozen)
        {
            foreach (var r in _racers)
            {
                var ai = r.car.GetComponent<RivalAI>();
                if (ai) ai.enabled = !frozen;
                r.car.Body.constraints = frozen ? RigidbodyConstraints.FreezePositionX | RigidbodyConstraints.FreezePositionZ | RigidbodyConstraints.FreezeRotation : RigidbodyConstraints.None;
            }
        }

        void Update()
        {
            if (!Running) return;
            if (CountdownLeft > 0f)
            {
                CountdownLeft -= Time.deltaTime;
                if (CountdownLeft <= 0f) SetFrozen(false);
                return;
            }
            RaceTime += Time.deltaTime;

            var player = _racers.FirstOrDefault(r => r.isPlayer);
            if (type == RaceType.Drift && player != null && player.car.IsDrifting)
                DriftScore += Mathf.Abs(player.car.DriftAngle) * player.car.SpeedKmh * 0.01f * Time.deltaTime * 10f;

            var ordered = _racers.OrderByDescending(Progress).ToList();
            PlayerPosition = ordered.FindIndex(r => r.isPlayer) + 1;
        }

        float Progress(Racer r)
        {
            if (r.finished) return 100000f - _finishOrder.IndexOf(r);
            int total = r.lap * checkpoints.Length + r.nextCp;
            var next = checkpoints[Mathf.Clamp(r.nextCp, 0, checkpoints.Length - 1)].transform.position;
            return total * 1000f - Vector3.Distance(r.car.transform.position, next);
        }

        public void OnCheckpoint(RaceCheckpoint cp, CarController car)
        {
            if (!Running || CountdownLeft > 0f) return;
            var r = _racers.FirstOrDefault(x => x.car == car);
            if (r == null || r.finished || cp.index != r.nextCp) return;

            r.nextCp++;
            if (r.nextCp >= checkpoints.Length)
            {
                if (type == RaceType.Circuit && r.lap + 1 < laps) { r.lap++; r.nextCp = 0; return; }
                r.finished = true; r.finishTime = RaceTime;
                _finishOrder.Add(r);
                if (r.isPlayer) Finish(_finishOrder.Count);
            }
        }

        void Finish(int position)
        {
            Running = false;
            int money = position - 1 < moneyByPosition.Length ? moneyByPosition[position - 1] : 0;
            if (type == RaceType.Drift) money += Mathf.RoundToInt(DriftScore);
            PlayerProfile.AddMoney(money);
            if (position == 1)
            {
                PlayerProfile.AddReputation(reputationForWin);
                if (!PlayerProfile.Data.completedRaces.Contains(raceId)) PlayerProfile.Data.completedRaces.Add(raceId);
            }
            PlayerProfile.Save();
            GameEvents.RaiseRaceFinished(raceId, position);
        }
    }
}
