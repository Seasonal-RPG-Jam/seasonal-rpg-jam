using System.Collections;
using UnityEngine;
using VampireService.Core;
using VampireService.Model;
using VampireService.UI;

namespace VampireService.Presentation
{
    // RiddleCardPresenter unlocks one riddle at a time and resets to Day 1, riddle 1 in its Start.
    // The GDD hands out a whole day's riddles at once, so this steps it forward to the day's last riddle.
    // Replace with a direct "unlock day" call if RiddleCardPresenter gets one.
    public sealed class RiddleCardSync : MonoBehaviour
    {
        [SerializeField]
        private GameBootstrap bootstrap;

        [SerializeField]
        private RiddleCardPresenter riddleCard;

        [Tooltip("Must match RiddleCardPresenter's Targets Per Day.")]
        [SerializeField, Min(1)]
        private int riddlesPerDay = 3;

        // How far past Day 1, riddle 1 the card has been advanced.
        private int unlockedIndex;

        private void OnEnable()
        {
            bootstrap.Events.DayStarted += HandleDayStarted;
        }

        private void OnDisable()
        {
            bootstrap.Events.DayStarted -= HandleDayStarted;
            StopAllCoroutines();
        }

        private void HandleDayStarted(DayState day)
        {
            StartCoroutine(UnlockDay(day.DayNumber, day.Requests.Count));
        }

        private IEnumerator UnlockDay(int dayNumber, int riddleCount)
        {
            // Day 1 starts in the same frame as the scene, before the card's own Start has run.
            yield return null;

            int target = (dayNumber - 1) * riddlesPerDay + riddleCount - 1;

            while (unlockedIndex < target)
            {
                riddleCard.AdvanceToNextTarget();
                unlockedIndex++;
            }
        }
    }
}
