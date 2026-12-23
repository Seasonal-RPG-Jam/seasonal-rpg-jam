using UnityEngine;
using VampireService.Core;
using VampireService.UI;
using Yarn.Unity;

namespace VampireService.Presentation
{
    public sealed class IntroPresenter : MonoBehaviour
    {
        private const string IntroNode = "Beginning";

        [SerializeField] private GameBootstrap bootstrap;
        [SerializeField] private DialogueRunner runner;
        [SerializeField] private GameMapView mapView;

        [Tooltip("Go straight to day 1 while testing.")]
        [SerializeField] private bool skipIntro;

        private void Start()
        {
            PlayIntro().Forget();
        }

        private async YarnTask PlayIntro()
        {
            bootstrap.Flow.StartNewRun();

            if (!skipIntro)
            {
                mapView?.SetLinearStage(0);
                await runner.StartDialogue(IntroNode);
                await runner.DialogueTask;

                if (this == null)
                    return;
            }

            mapView?.SetLinearStage(1);
        }
    }
}
