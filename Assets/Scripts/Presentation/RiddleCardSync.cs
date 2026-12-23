using System.Collections;
using UnityEngine;
using VampireService.Core;
using VampireService.Model;
using VampireService.Systems.Dispatch;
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
            bootstrap.Events.DispatchResolved += HandleDispatchResolved;
        }

        private void OnDisable()
        {
            bootstrap.Events.DayStarted -= HandleDayStarted;
            bootstrap.Events.DispatchResolved -= HandleDispatchResolved;
            StopAllCoroutines();
        }

        private void HandleDayStarted(DayState day)
        {
            StartCoroutine(UnlockDay(day.DayNumber));
        }

        private void HandleDispatchResolved(DispatchResult result)
        {
            if (!result.Combat.AgentWon)
                return;

            DayState day = bootstrap.Flow?.CurrentDay;
            if (day == null)
                return;

            var requests = day.Scenario.Requests;
            for (int i = 0; i < requests.Count; i++)
            {
                if (requests[i].target != null && requests[i].target.BloodType == result.Npc.BloodType)
                {
                    riddleCard.MarkTargetCompleted(day.DayNumber, i + 1);
                    break;
                }
            }
        }

        private IEnumerator UnlockDay(int dayNumber)
        {
            yield return null;
            riddleCard.UnlockDay(dayNumber);
        }
    }
}
