using UnityEngine;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine.UIElements;
using Yarn.Unity;
using Yarn;
using FMODUnity;

namespace VampireService.UI
{
    public class RiddleCardPresenter : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private UIDocument _hudDocument;
        [SerializeField] private YarnProject _yarnProject;

        [Header("Progression")]
        [SerializeField] private int _currentDay = 1;
        [SerializeField] private int _currentTarget = 1;
        [SerializeField] private int _maxDays = 3;
        [SerializeField] private int _targetsPerDay = 3;

        [Header("FMOD UI Sounds")]
        [SerializeField] private EventReference _hoverSound;
        [SerializeField] private EventReference _clickSound;
        [SerializeField] private EventReference _backSound;
        [SerializeField] private EventReference _pageFlipSound;


        private int _unlockedIndex;
        private int _viewedIndex;

        private VisualElement _riddleModal;
        private Label _riddleNumberLabel;
        private Label _riddleBodyLabel;
        private Label _dayCounterLabel;
        private Button _prevButton;
        private Button _nextButton;
        private Button _closeButton;
        private Button _readRiddleButton;

        private void OnEnable()
        {
            VisualElement root = _hudDocument.rootVisualElement;
            if(root == null) return;

            _riddleModal = root.Q<VisualElement>("RiddleCardInstance");
            _riddleNumberLabel = root.Q<Label>("Lbl_RiddleNumber");
            _riddleBodyLabel = root.Q<Label>("Lbl_RiddleBody");
            _dayCounterLabel = root.Q<Label>("Lbl_DayCounter");
            _prevButton = root.Q<Button>("Btn_PrevRiddle");
            _nextButton = root.Q<Button>("Btn_NextRiddle");
            _closeButton = root.Q<Button>("Btn_CloseRiddle");
            _readRiddleButton = root.Q<Button>("Btn_ConsultBoss");

            _prevButton?.RegisterCallback<PointerEnterEvent>(HandleHover);
            _nextButton?.RegisterCallback<PointerEnterEvent>(HandleHover);
            _closeButton?.RegisterCallback<PointerEnterEvent>(HandleHover);

            _prevButton?.RegisterCallback<FocusInEvent>(HandleFocusIn);
            _nextButton?.RegisterCallback<FocusInEvent>(HandleFocusIn);
            _closeButton?.RegisterCallback<FocusInEvent>(HandleFocusIn);

            _riddleModal?.RegisterCallback<NavigationCancelEvent>(HandleNavigationCancel);


            if (_prevButton != null)
                _prevButton.clicked += ShowPreviousRiddle;

            if (_nextButton != null)
                _nextButton.clicked += ShowNextRiddle;

            if (_closeButton != null)
                _closeButton.clicked += HideCard;

            if (_readRiddleButton != null)
                _readRiddleButton.clicked += OpenCurrentMidShift;

            if (_riddleModal != null)
            {
                _riddleModal.focusable = true;
                _riddleModal.RegisterCallback<NavigationMoveEvent>(HandleNavigationMove);
            }
        }

        private void OnDisable()
        {

            _prevButton?.UnregisterCallback<PointerEnterEvent>(HandleHover);
            _nextButton?.UnregisterCallback<PointerEnterEvent>(HandleHover);
            _closeButton?.UnregisterCallback<PointerEnterEvent>(HandleHover);

            _prevButton?.UnregisterCallback<FocusInEvent>(HandleFocusIn);
            _nextButton?.UnregisterCallback<FocusInEvent>(HandleFocusIn);
            _closeButton?.UnregisterCallback<FocusInEvent>(HandleFocusIn);

            _riddleModal?.UnregisterCallback<NavigationCancelEvent>(HandleNavigationCancel);

            if(_prevButton != null)
                _prevButton.clicked -= ShowPreviousRiddle;

            if (_nextButton != null)
                _nextButton.clicked -= ShowNextRiddle;

            if (_closeButton != null)
                _closeButton.clicked -= HideCard;

            if (_readRiddleButton != null)
                _readRiddleButton.clicked -= OpenCurrentMidShift;

            if (_riddleModal != null)
                _riddleModal.UnregisterCallback<NavigationMoveEvent>(HandleNavigationMove);
        }
        private void Start()
        {
            _unlockedIndex = ToLinearIndex(_currentDay, _currentTarget);
            _viewedIndex = _unlockedIndex;
            ShowRiddleAtIndex(_viewedIndex, "BEGIN SHIFT");
        }
        public void AdvanceToNextTarget()
        {
            _currentTarget++;
            if(_currentTarget > _targetsPerDay)
            {
                _currentTarget = 1;
                _currentDay++;
            }

            if(_currentDay > _maxDays)
            {
                Debug.Log("all 3 days complete!");
                return;
            }

            _unlockedIndex = ToLinearIndex(_currentDay, _currentTarget);
            _viewedIndex = _unlockedIndex;
            ShowRiddleAtIndex(_viewedIndex, _currentTarget == 1 ? "BEGIN SHIFT" : "NEXT TARGET"); 
        }
        private void OpenCurrentMidShift()
        {
            RuntimeManager.PlayOneShot(_clickSound);
            _viewedIndex = _unlockedIndex;
            ShowRiddleAtIndex(_viewedIndex, "CLOSE");
        }
        private void ShowPreviousRiddle()
        {
            if(_viewedIndex <= 0) return;
            _viewedIndex--;
            PlayPageFlip();
            AnimatePageSwap(-1);
        }
        private void ShowNextRiddle()
        {
            if(_viewedIndex >= _unlockedIndex) return;
            _viewedIndex++;
            PlayPageFlip();
            AnimatePageSwap(1);
        }
        private void HandleNavigationMove(NavigationMoveEvent evt)
        {
            if (_riddleModal == null || _riddleModal.style.display == DisplayStyle.None) return;

            if (evt.direction == NavigationMoveEvent.Direction.Left)
            {
                evt.StopPropagation();
                ShowPreviousRiddle();
            }
            else if (evt.direction == NavigationMoveEvent.Direction.Right)
            {
                evt.StopPropagation();
                ShowNextRiddle();
            }
        }
        private void ShowRiddleAtIndex(int index, string buttonText)
        {
            _viewedIndex = Mathf.Clamp(index, 0, _unlockedIndex);

            if (_dayCounterLabel != null)
                _dayCounterLabel.text = $"Day {_currentDay}/{_maxDays}";

            if (_closeButton != null)
                _closeButton.text = buttonText;

                RefreshViewedCard();

                if (_riddleModal != null)
            {
                _riddleModal.style.display = DisplayStyle.Flex;
                _riddleModal.Focus();
            }
        }
        private void RefreshViewedCard()
        {
            FromLinearIndex(_viewedIndex, out int day, out int target);

            string nodeName = $"Riddle_D{day}_T{target}";
            bool isCompleted = _viewedIndex < _unlockedIndex;

            if (_riddleNumberLabel != null)
            {
                _riddleNumberLabel.text = isCompleted
                    ? $"DAY {day} — TARGET {target} (COMPLETED)"
                    : $"DAY {day} — TARGET {target}";
            }

            if (_riddleBodyLabel != null)
                _riddleBodyLabel.text = ReadNodeBodyText(nodeName);

            _prevButton?.SetEnabled(_viewedIndex > 0);
            _nextButton?.SetEnabled(_viewedIndex < _unlockedIndex);
        }

        private void HideCard()
        {
            if (_riddleModal == null || _riddleModal.style.display == DisplayStyle.None) return;

            EventReference closeSound = !_backSound.IsNull ? _backSound : _clickSound;
            RuntimeManager.PlayOneShot(closeSound);
            _riddleModal.style.display = DisplayStyle.None;
        }

        private int ToLinearIndex(int day, int target)
        {
            int maxIndex = (_maxDays * _targetsPerDay) - 1;
            return Mathf.Clamp(((day-1) * _targetsPerDay) + (target - 1), 0, maxIndex);
        }

        private void FromLinearIndex(int index, out int day, out int target)
        {
            day = (index / _targetsPerDay) + 1;
            target = (index % _targetsPerDay) + 1;
        }

        private string ReadNodeBodyText(string nodeName)
        {
            if (_yarnProject == null || System.Array.IndexOf(_yarnProject.NodeNames, nodeName) < 0)
                return $"Missing Yarn node: {nodeName}";

            var lines = new List<string>();
            foreach (string lineId in _yarnProject.GetLineIDsForNodes(new[] { nodeName }))
            {
                string raw = _yarnProject.baseLocalization.GetLocalizedString(lineId);
                if (string.IsNullOrEmpty(raw)) continue;

                foreach (string part in raw.Replace("\\n", "\n").Split('\n'))
                {
                    string cleaned = Regex.Replace(part, @"\s*#[^\s]+", "");
                    int colon = cleaned.IndexOf(':');
                    if (colon >= 0)
                        cleaned = cleaned.Substring(colon + 1);

                    cleaned = cleaned.Trim();
                    if (!string.IsNullOrEmpty(cleaned))
                        lines.Add(cleaned);
                }
            }

            return string.Join("\n", lines);
        }

        private void AnimatePageSwap(int direction)
        {
            string swapClass = direction < 0 ? "riddle-swapping-prev" : "riddle-swapping-next";

            _riddleNumberLabel?.AddToClassList(swapClass);
            _riddleBodyLabel?.AddToClassList(swapClass);

            RefreshViewedCard();

            _riddleModal?.schedule.Execute(() =>
            {
                _riddleNumberLabel?.RemoveFromClassList(swapClass);
                _riddleBodyLabel?.RemoveFromClassList(swapClass);
            }).ExecuteLater(16);
        }

        private void HandleHover(PointerEnterEvent evt)
        {
            if (evt.currentTarget is VisualElement ve && !ve.enabledInHierarchy) return;
            RuntimeManager.PlayOneShot(_hoverSound);
        }

        private void HandleFocusIn(FocusInEvent evt)
        {
            if (evt.currentTarget is VisualElement ve && !ve.enabledInHierarchy) return;
            RuntimeManager.PlayOneShot(_hoverSound);
        }

        private void HandleNavigationCancel(NavigationCancelEvent evt)
        {
            if (_riddleModal == null || _riddleModal.style.display == DisplayStyle.None) return;

            evt.StopPropagation();
            HideCard();
        }

        private void PlayPageFlip()
        {
            EventReference sound = !_pageFlipSound.IsNull ? _pageFlipSound : _clickSound;
            RuntimeManager.PlayOneShot(sound);
        }
    }
}
