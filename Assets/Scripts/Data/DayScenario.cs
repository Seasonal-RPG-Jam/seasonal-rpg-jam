using System;
using System.Collections.Generic;
using UnityEngine;
using VampireService.Data.Consequences;

namespace VampireService.Data
{
    [CreateAssetMenu(menuName = "Vampire Service/Day Scenario", fileName = "New Day")]
    public sealed class DayScenario : ScriptableObject
    {
        public const int ExpectedRequestCount = 3;

        [Serializable]
        public struct RequestSpec
        {
            public NpcArchetypeDefinition target;

            [Min(1)]
            public int amount;

            [Tooltip("Yarn node with this riddle's text. Leave empty for Riddle_D{day}_T{number}.")]
            public string riddleNode;

            public RequestSpec(NpcArchetypeDefinition target, int amount, string riddleNode = null)
            {
                this.target = target;
                this.amount = amount;
                this.riddleNode = riddleNode;
            }

            public string GetRiddleNode(int dayNumber, int requestNumber)
            {
                return string.IsNullOrWhiteSpace(riddleNode)
                    ? $"Riddle_D{dayNumber}_T{requestNumber}"
                    : riddleNode;
            }
        }

        [SerializeField]
        private RequestSpec[] requests = Array.Empty<RequestSpec>();

        [Header("Yarn Nodes")]
        [SerializeField]
        private string introNode;

        [SerializeField]
        private string successNode;

        [SerializeField]
        private string failureNode;

        [Header("Failure")]
        [SerializeField]
        private ConsequenceDefinition failureConsequence;

        [SerializeField]
        private bool isTutorial;

        public IReadOnlyList<RequestSpec> Requests => requests;
        public string IntroNode => introNode;
        public string SuccessNode => successNode;
        public string FailureNode => failureNode;
        public ConsequenceDefinition FailureConsequence => failureConsequence;
        public bool IsTutorial => isTutorial;

        internal List<string> Validate()
        {
            var problems = new List<string>();
            var safeRequests = requests ?? Array.Empty<RequestSpec>();

            if (safeRequests.Length != ExpectedRequestCount)
            {
                problems.Add(
                    $"Has {safeRequests.Length} requests, expected {ExpectedRequestCount}."
                );
            }

            for (int i = 0; i < safeRequests.Length; i++)
            {
                if (safeRequests[i].target == null)
                {
                    problems.Add($"Request {i + 1} has no target.");
                }

                if (safeRequests[i].amount < 1)
                {
                    problems.Add($"Request {i + 1} amount must be at least 1.");
                }
            }

            if (string.IsNullOrWhiteSpace(introNode))
                problems.Add("Intro node is empty.");
            if (string.IsNullOrWhiteSpace(successNode))
                problems.Add("Success node is empty.");
            if (string.IsNullOrWhiteSpace(failureNode))
                problems.Add("Failure node is empty.");

            return problems;
        }

        private void OnValidate()
        {
            ValidationLog.Report(this, Validate());
        }

        internal static DayScenario CreateForTests(params RequestSpec[] requests)
        {
            var day = CreateInstance<DayScenario>();
            day.name = "Test Day";
            day.requests = requests;
            day.introNode = "Test_Intro";
            day.successNode = "Test_Success";
            day.failureNode = "Test_Failure";
            return day;
        }
    }
}
