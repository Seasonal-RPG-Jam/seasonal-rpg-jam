using System;
using UnityEngine;
using UnityEngine.UIElements;
using FMODUnity;
using VampireService.Core;

namespace VampireService.UI
{
    public class DayStartView : MonoBehaviour
    {
        [Header("UI Document")]
        [SerializeField] private UIDocument _hudDocument;

        [Header("FMOD Audio")]
        [SerializeField] private EventReference _hoverSound;
        [SerializeField] private EventReference _beginShiftSound;

        // Programmer Hook (Output)
        public event Action OnBeginShiftClicked;

        private readonly DisposableBag _bindings = new DisposableBag();

        private VisualElement _modalRoot;
        private Label _dayHeaderLabel;
        private Label _riddleLabel;
        private Button _beginShiftButton;

        private void Awake()
        {
            if (_hudDocument == null)
                _hudDocument = GetComponent<UIDocument>();
        }

        private void OnEnable()
        {
            var root = _hudDocument.rootVisualElement;
            if (root == null) return;

            _modalRoot = root.Q<VisualElement>("DayStartModal");
            _dayHeaderLabel = root.Q<Label>("Lbl_DayHeader");
            _riddleLabel = root.Q<Label>("Lbl_DayRiddle");
            _beginShiftButton = root.Q<Button>("Btn_BeginShift");

            if (_beginShiftButton != null)
            {
                _beginShiftButton.RegisterCallback<ClickEvent>(HandleBeginShiftClicked);
                _beginShiftButton.RegisterCallback<PointerEnterEvent>(HandleButtonHover);
            }

            Hide();
        }

        private void OnDisable()
        {
            if (_beginShiftButton != null)
            {
                _beginShiftButton.UnregisterCallback<ClickEvent>(HandleBeginShiftClicked);
                _beginShiftButton.UnregisterCallback<PointerEnterEvent>(HandleButtonHover);
            }
        }

        private void OnDestroy() => _bindings.Dispose();

        private void HandleButtonHover(PointerEnterEvent evt) => RuntimeManager.PlayOneShot(_hoverSound);

        private void HandleBeginShiftClicked(ClickEvent evt)
        {
            RuntimeManager.PlayOneShot(_beginShiftSound);
            Hide();
            OnBeginShiftClicked?.Invoke();
        }

        // Programmer Hooks (Inputs)
        public void Show(int dayNumber, string riddleText)
        {
            if (_dayHeaderLabel != null)
                _dayHeaderLabel.text = $"DAY {dayNumber} — OVERLORD'S ORDER";

            if (_riddleLabel != null)
                _riddleLabel.text = riddleText;

            if (_modalRoot != null)
                _modalRoot.style.display = DisplayStyle.Flex;
        }

        public void Hide()
        {
            if (_modalRoot != null)
                _modalRoot.style.display = DisplayStyle.None;
        }

        public void Unbind() => _bindings.Clear();

        [ContextMenu("Test Show Day 1")]
        private void TestShow()
        {
            Show(1, "Bring me three draughts from smooth-talking charmers, and five from minds wired to machines.");
        }
    }
}
