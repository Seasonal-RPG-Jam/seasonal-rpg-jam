using System;
using System.Collections.Generic;
using UnityEngine;

namespace VampireService.Data
{
    [CreateAssetMenu(menuName = "Vampire Service/Day Scenario")]
    public sealed class DayScenario : ScriptableObject
    {
        [Serializable]
        public struct RequestSpec
        {
            public NpcArchetypeDefinition target;
            public int amount;

            [TextArea]
            public string handwrittenRiddle; // optional; overrides the generated line
        }

        [SerializeField]
        private RequestSpec[] _requests; // 3 per day

        [SerializeField]
        private string _introNode; // Yarn node names

        [SerializeField]
        private string _successNode;

        [SerializeField]
        private string _failureNode;

        [SerializeField]
        private ConsequenceDefinition _failureConsequence;

        [SerializeField]
        private bool _isTutorial;

        public IReadOnlyList<RequestSpec> Requests => _requests;
        public string IntroNode => _introNode;
        public string SuccessNode => _successNode;
        public string FailureNode => _failureNode;
        public ConsequenceDefinition FailureConsequence => _failureConsequence;
        public bool IsTutorial => _isTutorial;
    }
}
