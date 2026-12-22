using UnityEngine;
using VampireService.Model;

namespace VampireService.Data.Consequences
{
    // What happens to the run after a thumbs-down day.
    public abstract class ConsequenceDefinition : ScriptableObject
    {
        [SerializeField, TextArea]
        private string summary;

        public string Summary => summary;

        public abstract void Apply(RunState run);
    }
}
