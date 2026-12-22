using System;
using UnityEngine;
using UnityEngine.UIElements;
using FMODUnity;
using VampireService.Core;
using VampireService.Data.Enums;

namespace VampireService.UI
{
    public class BossNpcView : MonoBehaviour
    {
        [Header("UI Document")]
        [SerializeField] private UIDocument _hudDocument;

        [Header("FMOD Audio")]
        [SerializeField] private EventReference _hoverSound;
        [SerializeField] private EventReference _continueSound;

        // Programmer Hook (Output)
        public event Action OnContinueClicked;

        private readonly DisposableBag _bindings = new DisposableBag();

        private VisualElement _modalRoot;
        private VisualElement _portrait;
        private Label _titleLabel;
        private Label _dialogueLabel;
        private Label _subtextLabel;
        private Button _continueButton;

        private void Awake()
        {
            if (_hudDocument == null)
                _hudDocument = GetComponent<UIDocument>();
        }

        private void OnEnable()
        {
            var root = _hudDocument.rootVisualElement;
            if (root == null) return;

            _modalRoot = root.Q<VisualElement>("BossNpcModal");
            _portrait = root.Q<VisualElement>("Img_BossPortrait");
            _titleLabel = root.Q<Label>("Lbl_BossTitle");
            _dialogueLabel = root.Q<Label>("Lbl_BossDialogue");
            _subtextLabel = root.Q<Label>("Lbl_BossSubtext");
            _continueButton = root.Q<Button>("Btn_BossContinue");

            if (_continueButton != null)
            {
                _continueButton.RegisterCallback<ClickEvent>(HandleContinueClicked);
                _continueButton.RegisterCallback<PointerEnterEvent>(HandleHover);
            }

            Hide();
        }

        private void OnDisable()
        {
            if (_continueButton != null)
            {
                _continueButton.UnregisterCallback<ClickEvent>(HandleContinueClicked);
                _continueButton.UnregisterCallback<PointerEnterEvent>(HandleHover);
            }
        }

        private void OnDestroy() => _bindings.Dispose();

        private void HandleHover(PointerEnterEvent evt) => RuntimeManager.PlayOneShot(_hoverSound);

        private void HandleContinueClicked(ClickEvent evt)
        {
            RuntimeManager.PlayOneShot(_continueSound);
            Hide();
            OnContinueClicked?.Invoke();
        }

        // Programmer Hooks (Inputs)
        public void ShowRiddleReview(string riddleText, Sprite bossPortrait)
        {
            SetContent("THE OVERLORD'S RIDDLE", riddleText, "Return to the map when you're ready.", "BACK TO SHIFT", bossPortrait);
        }

        public void ShowDayEvaluation(bool isSuccess, string bossDialogue, int tokensAwarded, string consequenceText, Sprite bossPortrait)
        {
            string title = isSuccess ? "ORDER SATISFIED" : "ORDER BOTCHED";
            string subtext = isSuccess
                ? $"Reward: +{tokensAwarded} Stat Increase Tokens!"
                : $"Consequence: {consequenceText}";

            SetContent(title, bossDialogue, subtext, "CONTINUE", bossPortrait);
        }

        public void ShowEnding(EndingType endingType, string endingTitle, string epilogueText, Sprite bossPortrait)
        {
            string badge = endingType switch
            {
                EndingType.Good => "TRUE AWAKENING (GOOD ENDING)",
                EndingType.Neutral => "ENDLESS SHIFT (NEUTRAL ENDING)",
                EndingType.Bad => "FATAL APPETITE (BAD ENDING)",
                _ => "THE END"
            };

            SetContent(endingTitle, epilogueText, badge, "MAIN MENU", bossPortrait);
        }

        private void SetContent(string title, string dialogue, string subtext, string buttonText, Sprite portrait)
        {
            if (_titleLabel != null) _titleLabel.text = title;
            if (_dialogueLabel != null) _dialogueLabel.text = dialogue;
            if (_subtextLabel != null) _subtextLabel.text = subtext;
            if (_continueButton != null) _continueButton.text = buttonText;

            if (_portrait != null && portrait != null)
                _portrait.style.backgroundImage = new StyleBackground(portrait);

            if (_modalRoot != null)
                _modalRoot.style.display = DisplayStyle.Flex;
        }

        public void Hide()
        {
            if (_modalRoot != null)
                _modalRoot.style.display = DisplayStyle.None;
        }

        public void Unbind() => _bindings.Clear();

        [ContextMenu("Test Show Day Success")]
        private void TestShowSuccess()
        {
            ShowDayEvaluation(true, "Mmm... exquisite bouquet! Perhaps you aren't entirely useless after all.", 3, "", null);
        }

        [ContextMenu("Test Show Bad Ending")]
        private void TestShowBadEnding()
        {
            ShowEnding(EndingType.Bad, "A TASTE OF MANAGEMENT", "Starved for three nights, the Overlord eyes Toby the New Hire...", null);
        }
    }
}
