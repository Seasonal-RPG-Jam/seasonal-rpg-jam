using UnityEngine;
using UnityEngine.UIElements;
using VampireService.UI;

namespace VampireService.UI
{
    public class OverlordAssistantBridge : MonoBehaviour
    {
        [SerializeField] private UIDocument _hudDocument;
        [SerializeField] private GameMapView _mapView;
        [SerializeField] private BossNpcView _bossView;
        [SerializeField] private Sprite _overlordPortrait;
        [TextArea(2, 4)]
        [SerializeField] private string _defaultRiddleText = "Consult the clues in the top-left window before dispatching.";

        private VisualElement _bossModal;
        private Button _bossContinueBtn;
        private Focusable _previousFocus;

        private void Awake()
        {
            if (_hudDocument == null)
                _hudDocument = GetComponent<UIDocument>();
        }

        private void OnEnable()
        {
            var root = _hudDocument.rootVisualElement;
            if (root != null)
            {
                _bossModal = root.Q<VisualElement>("BossNpcModal");
                _bossContinueBtn = root.Q<Button>("Btn_BossContinue");
                root.RegisterCallback<KeyDownEvent>(HandleGlobalKeyDown, TrickleDown.TrickleDown);
                _bossModal?.RegisterCallback<NavigationCancelEvent>(HandleModalCancel);
            }

            if (_mapView != null)
                _mapView.OnConsultBossClicked += ToggleOverlordBox;

            if (_bossView != null)
                _bossView.OnContinueClicked += RestorePreviousFocus;
        }

        private void OnDisable()
        {
            var root = _hudDocument.rootVisualElement;
            root?.UnregisterCallback<KeyDownEvent>(HandleGlobalKeyDown, TrickleDown.TrickleDown);
            _bossModal?.UnregisterCallback<NavigationCancelEvent>(HandleModalCancel);

            if (_mapView != null)
                _mapView.OnConsultBossClicked -= ToggleOverlordBox;

            if (_bossView != null)
                _bossView.OnContinueClicked -= RestorePreviousFocus;
        }

        private void HandleGlobalKeyDown(KeyDownEvent evt)
        {
            if (evt.keyCode != KeyCode.F1) return;
            evt.StopPropagation();
            ToggleOverlordBox();
        }

        private void HandleModalCancel(NavigationCancelEvent evt)
        {
            if (_bossModal == null || _bossModal.style.display == DisplayStyle.None) return;
            evt.StopPropagation();
            _bossView?.Hide();
            RestorePreviousFocus();
        }

        public void ToggleOverlordBox()
        {
            if (_bossView == null || _bossModal == null) return;

            bool isOpen = _bossModal.style.display == DisplayStyle.Flex;
            if (isOpen)
            {
                _bossView.Hide();
                RestorePreviousFocus();
                return;
            }

            _previousFocus = _hudDocument.rootVisualElement?.focusController?.focusedElement;
            _bossView.ShowRiddleReview(_defaultRiddleText, _overlordPortrait);
            _bossContinueBtn?.Focus();
        }

        private void RestorePreviousFocus()
        {
            _previousFocus?.Focus();
            _previousFocus = null;
        }
    }
}
