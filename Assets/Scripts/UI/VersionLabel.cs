using UnityEngine;

namespace VampireService
{
    using UnityEngine;
    using UnityEngine.UIElements;

    public class VersionLabel : MonoBehaviour
    {
        private void OnEnable()
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            root.Q<Label>("version-label").text = $"v{Application.version}";
        }
    }
}
