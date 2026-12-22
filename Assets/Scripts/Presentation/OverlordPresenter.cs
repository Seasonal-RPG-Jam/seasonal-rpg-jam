using System;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using VampireService.Core;
using VampireService.Data.Enums;
using VampireService.Model;
using VampireService.UI;
using Yarn.Unity;

namespace VampireService.Presentation
{
    // The Overlord's screens: the day's riddles, his judgment, the ending, and riddle reviews
    // from the map's Consult button. Judgments and endings play their Yarn dialogue first.
    public sealed class OverlordPresenter : MonoBehaviour
    {
        [Serializable]
        private struct EndingText
        {
            public string title;

            [TextArea]
            public string epilogue;
        }

        private enum BossScreen
        {
            None,
            RiddleReview,
            DayResult,
            Ending,
        }

        [SerializeField]
        private GameBootstrap bootstrap;

        [SerializeField]
        private DayStartView dayStartView;

        [SerializeField]
        private BossNpcView bossView;

        [SerializeField]
        private GameMapView mapView;

        [SerializeField]
        private BattlePresenter battle;

        [SerializeField]
        private OverlordDialogue dialogue;

        [SerializeField]
        private YarnProject yarnProject;

        [SerializeField]
        private Sprite overlordPortrait;

        [SerializeField]
        private string mainMenuScene = "MainMenu";

        [Tooltip("Temporary: skips the day start window while it isn't in the HUD.")]
        [SerializeField]
        private bool skipDayIntro;

        // Only shown when a day has no Yarn node yet.
        [Header("Placeholder Judgment Lines")]
        [SerializeField, TextArea]
        private string goodDayLine =
            "Mmm... exquisite. Perhaps you aren't entirely useless after all.";

        [SerializeField, TextArea]
        private string neutralDayLine = "Passable. Barely. I expect better tomorrow.";

        [SerializeField, TextArea]
        private string badDayLine =
            "Is this some kind of joke? I asked for a meal, not your excuses.";

        [Header("Endings")]
        [SerializeField]
        private EndingText goodEnding;

        [SerializeField]
        private EndingText neutralEnding;

        [SerializeField]
        private EndingText badEnding;

        private RiddleTextReader riddles;
        private IDisposable phaseBinding;
        private BossScreen bossScreen;

        private GameFlowController Flow => bootstrap.Flow;

        private void Awake()
        {
            riddles = new RiddleTextReader(yarnProject);
        }

        private void OnEnable()
        {
            phaseBinding = Flow.Phase.Subscribe(ShowForPhase, invokeNow: false);
            dayStartView.OnBeginShiftClicked += HandleBeginShift;
            bossView.OnContinueClicked += HandleBossContinue;
            mapView.OnConsultBossClicked += HandleConsult;
            battle.PlaybackFinished += HandleBattleFinished;
        }

        private void OnDisable()
        {
            phaseBinding?.Dispose();
            dayStartView.OnBeginShiftClicked -= HandleBeginShift;
            bossView.OnContinueClicked -= HandleBossContinue;
            mapView.OnConsultBossClicked -= HandleConsult;
            battle.PlaybackFinished -= HandleBattleFinished;
        }

        private void ShowForPhase(GamePhase phase)
        {
            switch (phase)
            {
                case GamePhase.DayIntro:
                    if (skipDayIntro)
                        Flow.FinishIntro();
                    else
                        dayStartView.Show(Flow.CurrentDay.DayNumber, AllRiddles(Flow.CurrentDay));
                    break;

                // The day can end on the last dispatch, so let that fight finish playing first.
                case GamePhase.DayResult when !battle.IsPlaying:
                    ShowDayResult(Flow.LastOutcome).Forget();
                    break;

                case GamePhase.Ending when !battle.IsPlaying:
                    ShowEnding(Flow.FinalEnding ?? EndingType.Neutral).Forget();
                    break;
            }
        }

        private void HandleBattleFinished()
        {
            ShowForPhase(Flow.Phase.Value);
        }

        private async YarnTask ShowDayResult(DayOutcome outcome)
        {
            bool played = await dialogue.PlayDayResult(outcome, Flow.Run.TotalScore);

            // The scene can unload while he's still talking.
            if (this == null)
                return;

            string text = $"{outcome.Score}/{outcome.MaxScore} correct.";
            if (!played)
                text = $"{PlaceholderLine(outcome.Rating)}\n\n{text}";

            string penalty =
                outcome.Consequence != null
                    ? outcome.Consequence.Summary
                    : "None. He's merely disappointed.";

            // BossNpcView only knows success or failure; a neutral day shows as a failure with no penalty.
            bossScreen = BossScreen.DayResult;
            bossView.ShowDayEvaluation(
                outcome.Rating == DayRating.Good,
                text,
                outcome.StatTokens,
                penalty,
                overlordPortrait
            );
        }

        private string PlaceholderLine(DayRating rating)
        {
            return rating switch
            {
                DayRating.Good => goodDayLine,
                DayRating.Neutral => neutralDayLine,
                _ => badDayLine,
            };
        }

        private async YarnTask ShowEnding(EndingType ending)
        {
            bool played = await dialogue.PlayEnding(ending, Flow.Run.TotalScore);
            if (this == null)
                return;

            var text = ending switch
            {
                EndingType.Good => goodEnding,
                EndingType.Bad => badEnding,
                _ => neutralEnding,
            };

            string tally =
                $"Final tally: {Flow.Run.TotalScore}/{bootstrap.Config.MaxScore} correct blood types.";

            bossScreen = BossScreen.Ending;
            bossView.ShowEnding(
                ending,
                text.title,
                played ? tally : $"{text.epilogue}\n\n{tally}",
                overlordPortrait
            );
        }

        private void HandleBeginShift()
        {
            if (Flow.Phase.Value == GamePhase.DayIntro)
            {
                Flow.FinishIntro();
            }
        }

        private void HandleConsult()
        {
            if (Flow.Phase.Value != GamePhase.Dispatching)
            {
                return;
            }

            bossScreen = BossScreen.RiddleReview;
            bossView.ShowRiddleReview(AllRiddles(Flow.CurrentDay), overlordPortrait);
        }

        private void HandleBossContinue()
        {
            var screen = bossScreen;
            bossScreen = BossScreen.None;

            if (screen == BossScreen.DayResult)
            {
                Flow.ContinueFromResult();
            }
            else if (screen == BossScreen.Ending)
            {
                LoadMainMenu();
            }
        }

        private string AllRiddles(DayState day)
        {
            return string.Join(
                "\n\n",
                day.Requests.Select((r, i) => $"{i + 1}. {riddles.Read(r.RiddleNode)}")
            );
        }

        private void LoadMainMenu()
        {
            if (SceneLoader.Instance != null)
                SceneLoader.Instance.LoadScene(mainMenuScene);
            else
                SceneManager.LoadScene(mainMenuScene);
        }
    }
}
