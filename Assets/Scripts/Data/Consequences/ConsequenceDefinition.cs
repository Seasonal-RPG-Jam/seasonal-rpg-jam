using UnityEngine;

namespace VampireService.Data.Consequences
{
    // Apply(RunState) and the concrete consequences land with the Model commit.
    public abstract class ConsequenceDefinition : ScriptableObject
    {
        [SerializeField, TextArea]
        private string summary;

        public string Summary => summary;
    }
}
