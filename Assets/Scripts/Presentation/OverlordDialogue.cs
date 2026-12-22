using System;
using UnityEngine;
using VampireService.Data.Enums;
using VampireService.Model;
using Yarn.Unity;

namespace VampireService.Presentation
{
    // Hands the scores to Yarn and plays the Overlord's nodes.
    // Each Play method returns false if the writers haven't made that node yet.
    public sealed class OverlordDialogue : MonoBehaviour
    {
        private const string EndingNode = "Overlord_Ending";

        [SerializeField]
        private DialogueRunner runner;

        public YarnTask<bool> PlayDayResult(DayOutcome outcome, int totalScore)
        {
            var storage = runner.VariableStorage;
            storage.SetValue("$day_score", outcome.Score);
            storage.SetValue("$day_rating", outcome.Rating.ToString().ToLowerInvariant());
            storage.SetValue("$total_score", totalScore);

            return Play($"Overlord_D{outcome.DayNumber}_Result");
        }

        public YarnTask<bool> PlayEnding(EndingType ending, int totalScore)
        {
            var storage = runner.VariableStorage;
            storage.SetValue("$total_score", totalScore);
            storage.SetValue("$ending", ending.ToString().ToLowerInvariant());

            return Play(EndingNode);
        }

        private async YarnTask<bool> Play(string node)
        {
            if (Array.IndexOf(runner.YarnProject.NodeNames, node) < 0)
            {
                Debug.LogWarning($"No Yarn node named {node}, using the placeholder line.", this);
                return false;
            }

            if (runner.IsDialogueRunning)
                await runner.Stop();

            // StartDialogue returns once the first line is up, DialogueTask once the last one is done.
            await runner.StartDialogue(node);
            await runner.DialogueTask;
            return true;
        }
    }
}
