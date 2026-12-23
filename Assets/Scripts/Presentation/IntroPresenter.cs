using UnityEngine;
using VampireService.Core;
using VampireService.UI;
using Yarn.Unity;

namespace VampireService.Presentation
{
    // Plays the opening and tutorial, then starts the run.
    // Turn off GameBootstrap's "Start Run On Start", since this starts it instead.
    public sealed class IntroPresenter : MonoBehaviour
    {
        // Beginning jumps to Tutorial on its own.
        private const string IntroNode = "Beginning";

        [SerializeField]
        private GameBootstrap bootstrap;

        [SerializeField]
        private DialogueRunner runner;

        [SerializeField]
        private GameMapView mapView;

        [Tooltip("Go straight to day 1 while testing.")]
        [SerializeField]
        private bool skipIntro;

        private void Start()
        {
            PlayIntro().Forget();
        }

        private async YarnTask PlayIntro()
        {
            if (!skipIntro)
            {
                mapView.SetLinearStage(0);
                await runner.StartDialogue(IntroNode);
                await runner.DialogueTask;

                if (this == null)
                    return;
            }

            // Day 1 rebuilds the pins and agent cards, which clears the tutorial's.
            bootstrap.Flow.StartNewRun();
        }
    }
}
