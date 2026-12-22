using System.Collections;
using UnityEngine;
using VampireService.Core;
using VampireService.Model;
using VampireService.UI;

namespace VampireService.Presentation
{
    public sealed class RiddleCardSync : MonoBehaviour
    {
        [SerializeField]
        private GameBootstrap bootstrap;

        [SerializeField]
        private RiddleCardPresenter riddleCard;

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
            StartCoroutine(UnlockDay(day.DayNumber));
        }

        private IEnumerator UnlockDay(int dayNumber)
        {
            // Day 1 starts before the card's own Start, which would reset it back to Day 1, Target 1.
            yield return null;
            riddleCard.UnlockDay(dayNumber);
        }
    }
}
