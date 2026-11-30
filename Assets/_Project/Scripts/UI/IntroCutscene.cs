using UnityEngine;

namespace RaceReaper.UI
{
    /// <summary>Opening cutscene for a new game: rooftops, the highway portal, the river bridge, then the player's car.</summary>
    public class IntroCutscene : MonoBehaviour
    {
        public GameFlow flow;
        public Transform player;

        void Start()
        {
            if (flow) flow.onNewGameStarted += PlayIntro;
        }

        public void PlayIntro()
        {
            if (!CutscenePlayer.Instance || !player) return;
            Vector3 p = player.position;
            CutscenePlayer.Instance.Play("intro", new[]
            {
                new CutsceneShot { cameraPosition = p + new Vector3(-60f, 70f, -60f), lookAt = p + new Vector3(120f, 10f, 160f), duration = 4f,
                    caption = "Ashport. The city never sleeps. It just waits.", transitionIn = TransitionStyle.StaticNoise },
                new CutsceneShot { cameraPosition = p + new Vector3(80f, 22f, 200f), lookAt = p + new Vector3(160f, 18f, 222f), duration = 3.5f,
                    caption = "Five crews run these streets. Five names on a list.", transitionIn = TransitionStyle.FlashCut },
                new CutsceneShot { cameraPosition = p + new Vector3(500f, 35f, 160f), lookAt = p + new Vector3(560f, 26f, 222f), duration = 3.5f,
                    caption = "Cops on every bridge. Feds behind them. Something worse behind the feds.", transitionIn = TransitionStyle.GlitchFade },
                new CutsceneShot { cameraPosition = p + new Vector3(4f, 1.2f, 8f), lookAt = p + Vector3.up * 0.6f, duration = 3f,
                    caption = "They call you the Reaper. Time to earn it.", transitionIn = TransitionStyle.FlashCut },
            });
        }
    }
}
