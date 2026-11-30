using System;
using RaceReaper.Core;
using RaceReaper.UI;
using UnityEngine;

namespace RaceReaper.Races
{
    /// <summary>
    /// Story beats around the five bosses: a three-shot intro before the first challenge (wide street,
    /// the rival grid, behind the player's car) and an outro after the win that reveals the next lead.
    /// Each plays once per save; captions come from BossStory.
    /// </summary>
    public class StoryDirector : MonoBehaviour
    {
        public static StoryDirector Instance { get; private set; }
        public float outroDelay = 2.5f;

        void Awake() => Instance = this;

        void Start()
        {
            if (CareerManager.Instance) CareerManager.Instance.BossDefeated += OnBossDefeated;
        }

        void OnDestroy()
        {
            if (CareerManager.Instance) CareerManager.Instance.BossDefeated -= OnBossDefeated;
        }

        public void PlayBossIntro(BossEntry boss, RaceManager race, Transform playerCar, Action then)
        {
            var story = BossStory.Get(boss.bossId);
            if (story == null || story.intro == null || story.intro.Length == 0 || !CutscenePlayer.Instance) { then?.Invoke(); return; }
            Vector3 grid = race.gridSlots != null && race.gridSlots.Length > 1 ? race.gridSlots[1].position : playerCar.position;
            Vector3 fwd = race.gridSlots != null && race.gridSlots.Length > 0 ? race.gridSlots[0].forward : playerCar.forward;
            Vector3 car = playerCar.position;
            var shots = new[]
            {
                new CutsceneShot { cameraPosition = grid + fwd * 60f + Vector3.up * 40f, lookAt = grid, duration = 3.6f, transitionIn = TransitionStyle.StaticNoise },
                new CutsceneShot { cameraPosition = grid + fwd * 7f + Vector3.Cross(Vector3.up, fwd) * 3f + Vector3.up * 1f, lookAt = grid + Vector3.up * 0.8f, duration = 3.4f, transitionIn = TransitionStyle.FlashCut },
                new CutsceneShot { cameraPosition = car - playerCar.forward * 7f + Vector3.up * 2.2f, lookAt = car + playerCar.forward * 20f, duration = 3.2f, transitionIn = TransitionStyle.GlitchFade },
            };
            for (int i = 0; i < shots.Length; i++) shots[i].caption = i < story.intro.Length ? story.intro[i] : "";
            shots[0].caption = "";   // the list card owns the first shot
            shots[0].duration = 3.8f;
            if (!PlayerProfile.Data.seenCutscenes.Contains("boss_intro_" + boss.bossId))
                CutscenePlayer.Instance.SetTitleCard(story.rank, boss.displayName, story.epithet, story.bio, story.ride);
            CutscenePlayer.Instance.Play("boss_intro_" + boss.bossId, shots, true, then);
        }

        void OnBossDefeated(BossEntry boss) => StartCoroutine(Outro(boss));

        System.Collections.IEnumerator Outro(BossEntry boss)
        {
            yield return new WaitForSeconds(outroDelay);
            var story = BossStory.Get(boss.bossId);
            var player = GameObject.FindGameObjectWithTag("Player");
            if (story == null || story.outro == null || !player || !CutscenePlayer.Instance) yield break;
            Vector3 p = player.transform.position, f = player.transform.forward;
            Vector3 side = Vector3.Cross(Vector3.up, f);
            var shots = new CutsceneShot[story.outro.Length];
            for (int i = 0; i < shots.Length; i++)
            {
                float a = i * 70f;
                Vector3 off = Quaternion.Euler(0f, a, 0f) * (side * 6f + f * 4f);
                shots[i] = new CutsceneShot
                {
                    cameraPosition = p + off + Vector3.up * (1.4f + i * 0.8f),
                    lookAt = p + Vector3.up * 0.8f,
                    duration = 3.8f,
                    caption = story.outro[i],
                    transitionIn = i == 0 ? TransitionStyle.FlashCut : TransitionStyle.GlitchFade,
                };
            }
            CutscenePlayer.Instance.Play("boss_outro_" + boss.bossId, shots);
        }
    }
}
