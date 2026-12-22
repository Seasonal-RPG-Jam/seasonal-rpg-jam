using UnityEngine;
using UnityEngine.UIElements;

namespace VampireService.UI
{
    public class BottomHintBarController : MonoBehaviour
    {
        private enum InputDeviceKind { Mouse, Keyboard, Gamepad }
        private enum PaneContext { Default, Goals, Agents, Map, Inspector, OverlordButton }

        [SerializeField] private UIDocument _hudDocument;

        private VisualElement _root;
        private Label _hintLabel;
        private InputDeviceKind _device = InputDeviceKind.Mouse;
        private PaneContext _context = PaneContext.Default;

        private float _lastKeyTime = -1f;

        private void Awake()
        {
            if (_hudDocument == null)
                _hudDocument = GetComponent<UIDocument>();
        }

        private void OnEnable()
        {
            _root = _hudDocument.rootVisualElement;
            if (_root == null) return;

            _hintLabel = _root.Q<Label>("Lbl_BottomHint");

            _root.RegisterCallback<PointerMoveEvent>(HandlePointerActivity, TrickleDown.TrickleDown);
            _root.RegisterCallback<PointerDownEvent>(HandlePointerActivity, TrickleDown.TrickleDown);
            _root.RegisterCallback<PointerEnterEvent>(HandlePointerEnter, TrickleDown.TrickleDown);
            _root.RegisterCallback<KeyDownEvent>(HandleKeyActivity, TrickleDown.TrickleDown);
            _root.RegisterCallback<FocusInEvent>(HandleFocusChanged, TrickleDown.TrickleDown);
            _root.RegisterCallback<NavigationMoveEvent>(HandleNavActivity, TrickleDown.TrickleDown);
            _root.RegisterCallback<NavigationSubmitEvent>(HandleNavActivity, TrickleDown.TrickleDown);
            _root.RegisterCallback<NavigationCancelEvent>(HandleNavActivity, TrickleDown.TrickleDown);

            RefreshHint();
        }

        private void OnDisable()
        {
            if (_root == null) return;

            _root.UnregisterCallback<PointerMoveEvent>(HandlePointerActivity, TrickleDown.TrickleDown);
            _root.UnregisterCallback<PointerDownEvent>(HandlePointerActivity, TrickleDown.TrickleDown);
            _root.UnregisterCallback<PointerEnterEvent>(HandlePointerEnter, TrickleDown.TrickleDown);
            _root.UnregisterCallback<KeyDownEvent>(HandleKeyActivity, TrickleDown.TrickleDown);
            _root.UnregisterCallback<FocusInEvent>(HandleFocusChanged, TrickleDown.TrickleDown);
            _root.UnregisterCallback<NavigationMoveEvent>(HandleNavActivity, TrickleDown.TrickleDown);
            _root.UnregisterCallback<NavigationSubmitEvent>(HandleNavActivity, TrickleDown.TrickleDown);
            _root.UnregisterCallback<NavigationCancelEvent>(HandleNavActivity, TrickleDown.TrickleDown);
        }

        private void HandlePointerActivity(EventBase evt)
        {
            SetDevice(InputDeviceKind.Mouse);
        }

        private void HandlePointerEnter(PointerEnterEvent evt)
        {
            SetContext(ResolveContext(evt.target as VisualElement));
        }

        private void HandleKeyActivity(KeyDownEvent evt)
        {
            _lastKeyTime = Time.unscaledTime;
            SetDevice(InputDeviceKind.Keyboard);
        }

        private void HandleNavActivity(EventBase evt)
        {
            bool recentKey = (Time.unscaledTime - _lastKeyTime) < 0.1f;
            SetDevice(recentKey ? InputDeviceKind.Keyboard : InputDeviceKind.Gamepad);
        }

        private void HandleFocusChanged(FocusInEvent evt)
        {
            SetContext(ResolveContext(evt.target as VisualElement));
        }

        private void SetDevice(InputDeviceKind next)
        {
            if (_device == next) return;
            _device = next;
            RefreshHint();
        }

        private void SetContext(PaneContext next)
        {
            if (_context == next) return;
            _context = next;
            RefreshHint();
        }

        private static PaneContext ResolveContext(VisualElement el)
        {
            for (VisualElement cur = el; cur != null; cur = cur.parent)
            {
                switch (cur.name)
                {
                    case "Btn_ConsultBoss": return PaneContext.OverlordButton;
                    case "GoalsPane": return PaneContext.Goals;
                    case "AgentsPane": return PaneContext.Agents;
                    case "img_CityMap":
                    case "MapLayer": return PaneContext.Map;
                    case "InspectorPane": return PaneContext.Inspector;
                }
            }
            return PaneContext.Default;
        }

        private void RefreshHint()
        {
            if (_hintLabel == null) return;

            string body = (_context, _device) switch
            {
                (PaneContext.Map, InputDeviceKind.Mouse) => "Move: Crosshair  |  Click: Inspect Pin  |  Wheel / Shift+Wheel: Scroll Map",
                (PaneContext.Map, InputDeviceKind.Keyboard) => "Arrows/WASD: Move Crosshair  |  Enter: Inspect Pin  |  Q/E: Pan  |  Esc: Leave Map",
                (PaneContext.Map, InputDeviceKind.Gamepad) => "Stick/D-Pad: Move Crosshair  |  A/Cross: Inspect Pin  |  B/Circle: Leave Map",

                (PaneContext.Goals, InputDeviceKind.Mouse) => "Click < / >: Flip Unlocked Riddles",
                (PaneContext.Goals, InputDeviceKind.Keyboard) => "Left/Right: Flip Unlocked Riddles  |  Tab: Next Pane",
                (PaneContext.Goals, InputDeviceKind.Gamepad) => "D-Pad Left/Right: Flip Unlocked Riddles",

                (PaneContext.Agents, InputDeviceKind.Mouse) => "Click Agent: Select / Inspect  |  Wheel: Scroll Roster",
                (PaneContext.Agents, InputDeviceKind.Keyboard) => "Up/Down: Browse Roster  |  Enter: Select Agent",
                (PaneContext.Agents, InputDeviceKind.Gamepad) => "Stick/D-Pad: Browse Roster  |  A/Cross: Select Agent",

                (PaneContext.Inspector, InputDeviceKind.Mouse) => "Click Dispatch / X: Confirm or Close Selection",
                (PaneContext.Inspector, InputDeviceKind.Keyboard) => "Enter: Confirm  |  Esc: Back to District Info",
                (PaneContext.Inspector, InputDeviceKind.Gamepad) => "A/Cross: Confirm  |  B/Circle: Back to District Info",

                (PaneContext.OverlordButton, InputDeviceKind.Mouse) => "Click: Toggle Overlord Dialogue",
                (PaneContext.OverlordButton, InputDeviceKind.Keyboard) => "Enter / F1: Toggle Overlord Dialogue",
                (PaneContext.OverlordButton, InputDeviceKind.Gamepad) => "A/Cross: Toggle Overlord Dialogue",

                (_, InputDeviceKind.Mouse) => "Click Map Pin or Agent Card to Inspect",
                (_, InputDeviceKind.Keyboard) => "Tab: Switch Pane  |  Enter: Select  |  Esc: Back",
                _ => "Stick/D-Pad: Navigate  |  A/Cross: Select  |  B/Circle: Back"
            };

            string overlordTag = _device == InputDeviceKind.Mouse ? "Click !: Overlord" : "F1: Overlord";
            _hintLabel.text = $"{body}   •   {overlordTag}";
        }
    }
}
