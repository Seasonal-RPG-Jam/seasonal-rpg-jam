using System;
using System.Threading;
using UnityEngine;
using UnityEngine.UIElements;
using FMODUnity;
using Yarn.Unity;
using VampireService.Data.Enums;
using VampireService.UI;


namespace VampireService.Dialogue
{
    public class VampireYarnDialogueView : DialoguePresenterBase
    {
        [Header("UI & Data References")]
        [SerializeField] private UIDocument _hudDocument;
        [SerializeField] private CharacterPortraitBankSO _portraitBank;

        [Header("FMOD Audio")]
        [SerializeField] private EventReference _hoverSound;
        [SerializeField] private EventReference _nextLineSound;
        [SerializeField] private EventReference _optionSelectSound;

        private VisualElement _backdrop;
        private VisualElement _portraitFrame;
        private VisualElement _layeredPortraitRoot;
        private Label _speakerLabel;
        private Label _lineLabel;
        private VisualElement _optionsContainer;
        private Button _nextButton;

        private bool _nextLineClicked;
        private DialogueOption _selectedOption;

        private void Awake()
        {
            if (_hudDocument == null)
                _hudDocument = GetComponent<UIDocument>();
        }

        private void OnEnable()
        {
            var root = _hudDocument.rootVisualElement;
            if (root == null) return;

            _backdrop = root.Q<VisualElement>("DialogueOverlay");
            if (_backdrop != null)
            {
                _portraitFrame = _backdrop.Q<VisualElement>("PortraitFrame");
                _layeredPortraitRoot = _backdrop.Q<VisualElement>("SpeakerLayeredPortrait");
                _speakerLabel = _backdrop.Q<Label>("Lbl_SpeakerName");
                _lineLabel = _backdrop.Q<Label>("Lbl_DialogueLine");
                _optionsContainer = _backdrop.Q<VisualElement>("OptionsContainer");
                _nextButton = _backdrop.Q<Button>("Btn_NextLine");
            }

            if (_nextButton != null)
            {
                _nextButton.focusable = true;
                _nextButton.RegisterCallback<ClickEvent>(HandleNextClicked);
                _nextButton.RegisterCallback<PointerEnterEvent>(_ => RuntimeManager.PlayOneShot(_hoverSound));
                _nextButton.RegisterCallback<FocusInEvent>(_ => RuntimeManager.PlayOneShot(_hoverSound));
            }

            HideOverlay();
        }

        private void OnDisable()
        {
            if (_nextButton != null)
                _nextButton.UnregisterCallback<ClickEvent>(HandleNextClicked);
        }

        public override YarnTask OnDialogueStartedAsync()
        {
            ShowOverlay();
            return YarnTask.CompletedTask;
        }

        public override async YarnTask RunLineAsync(LocalizedLine dialogueLine, LineCancellationToken token)
        {
            ShowOverlay();
            _nextLineClicked = false;

            _optionsContainer?.Clear();
            if (_nextButton != null) _nextButton.style.display = DisplayStyle.Flex;
            _nextButton?.Focus();

            string speaker = dialogueLine.CharacterName;
            Emotion emotion = ParseEmotionFromTags(dialogueLine.Metadata);

            if (_speakerLabel != null)
            {
                _speakerLabel.text = string.IsNullOrEmpty(speaker) ? "" : speaker.ToUpper();
                _speakerLabel.style.display = string.IsNullOrEmpty(speaker) ? DisplayStyle.None : DisplayStyle.Flex;
            }

            if (_lineLabel != null)
            {
                _lineLabel.text = dialogueLine.TextWithoutCharacterName.Text;
            }

            UpdateSpeakerPortrait(speaker, emotion);

            while (!_nextLineClicked && !token.IsNextContentRequested)
            {
                await YarnTask.Yield();
            }
        }

        public override async YarnTask<DialogueOption> RunOptionsAsync(DialogueOption[] dialogueOptions, LineCancellationToken cancellationToken)
        {
            ShowOverlay();
            _selectedOption = null;

            if (_nextButton != null) _nextButton.style.display = DisplayStyle.None;
            if (_optionsContainer == null) return null;

            _optionsContainer.Clear();
        
            for (int i = 0; i < dialogueOptions.Length; i++)
            {
                DialogueOption option = dialogueOptions[i];
                if (!option.IsAvailable) continue;

                Button optionBtn = new Button();
                optionBtn.focusable = true;
                optionBtn.text = option.Line.TextWithoutCharacterName.Text;
                optionBtn.AddToClassList("dialogue-option-btn");

                optionBtn.RegisterCallback<PointerEnterEvent>(_ => RuntimeManager.PlayOneShot(_hoverSound));
                optionBtn.focusable = true;
                optionBtn.RegisterCallback<ClickEvent>(_ =>
                {
                    RuntimeManager.PlayOneShot(_optionSelectSound);
                    _selectedOption = option;
                });

                _optionsContainer.Add(optionBtn);
            }

            Button firstOption = null;

            for (int i = 0; i < dialogueOptions.Length; i++)
            {
                DialogueOption option = dialogueOptions[i];
                if (!option.IsAvailable) continue;

                Button optionBtn = new Button();
                optionBtn.text = option.Line.TextWithoutCharacterName.Text;
                optionBtn.focusable = true;
                optionBtn.AddToClassList("dialogue-option-btn");

                optionBtn.RegisterCallback<PointerEnterEvent>(_ => RuntimeManager.PlayOneShot(_hoverSound));
                optionBtn.RegisterCallback<FocusInEvent>(_ => RuntimeManager.PlayOneShot(_hoverSound));
                optionBtn.RegisterCallback<ClickEvent>(_ =>
                {
                    RuntimeManager.PlayOneShot(_optionSelectSound);
                    _selectedOption = option;
                });

                _optionsContainer.Add(optionBtn);
                if (firstOption == null)
                    firstOption = optionBtn;
            }

            firstOption?.Focus();


            while (_selectedOption == null && !cancellationToken.IsNextContentRequested)
            {
                await YarnTask.Yield();
            }

            _optionsContainer.Clear();
            return _selectedOption;
        }

        public override YarnTask OnDialogueCompleteAsync()
        {
            HideOverlay();
            return YarnTask.CompletedTask;
        }

        private void HandleNextClicked(ClickEvent evt)
        {
            RuntimeManager.PlayOneShot(_nextLineSound);
            _nextLineClicked = true;
        }

        private void UpdateSpeakerPortrait(string speaker, Emotion emotion)
        {
            if (_portraitFrame == null) return;

            if (_portraitBank != null && _portraitBank.TryGetCharacter(speaker, out var entry))
            {
                _portraitFrame.style.display = DisplayStyle.Flex;

                if (entry.UseLayeredPortrait && _layeredPortraitRoot != null)
                {
                    _layeredPortraitRoot.style.display = DisplayStyle.Flex;
                    _portraitFrame.style.backgroundImage = StyleKeyword.None;
                    LayeredPortraitBinder.ApplyPortrait(_layeredPortraitRoot, entry.GetLayered(emotion));
                }
                else
                {
                    if (_layeredPortraitRoot != null) _layeredPortraitRoot.style.display = DisplayStyle.None;
                    Sprite sprite = entry.GetSprite(emotion);
                    _portraitFrame.style.backgroundImage = sprite != null ? new StyleBackground(sprite) : StyleKeyword.None;
                }
            }
            else
            {
                _portraitFrame.style.display = DisplayStyle.None;
            }
        }

        private Emotion ParseEmotionFromTags(string[] metadata)
        {
            if (metadata == null) return Emotion.Neutral;

            foreach (string tag in metadata)
            {
                if (tag.Equals("emotion:Happy", StringComparison.OrdinalIgnoreCase)) return Emotion.Happy;
                if (tag.Equals("emotion:Angry", StringComparison.OrdinalIgnoreCase)) return Emotion.Angry;
                if (tag.Equals("emotion:Sad", StringComparison.OrdinalIgnoreCase)) return Emotion.Sad;
            }
            return Emotion.Neutral;
        }

        private void ShowOverlay()
        {
            if (_backdrop == null) return;
            if (_backdrop.parent != null && _backdrop.parent.style.display == DisplayStyle.None)
                _backdrop.parent.style.display = DisplayStyle.Flex;

            _backdrop.style.display = DisplayStyle.Flex;
        }

        private void HideOverlay()
        {
            if (_backdrop != null)
                _backdrop.style.display = DisplayStyle.None;
        }
    }
}
