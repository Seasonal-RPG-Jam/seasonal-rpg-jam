using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using FMODUnity;
using VampireService.Core;
using VampireService.Data.Enums;

namespace VampireService.UI
{
    public class GameMapView : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private UIDocument _hudDocument;
        [SerializeField] private VisualTreeAsset _mapPinTemplate;

        [Header("FMOD Audio")]
        [SerializeField] private EventReference _hoverSound;
        [SerializeField] private EventReference _pinClickSound;
        [SerializeField] private EventReference _buttonClickSound;

        [SerializeField] private SettingsView _settingsView;
        private Button _settingsButton;

        // Programmer Hooks (Outputs)
        public event Action<string> OnMapPinClicked;
        public event Action OnConsultBossClicked;
        public event Action OnDeliverBloodClicked;

        private readonly DisposableBag _bindings = new DisposableBag();
        private readonly Dictionary<string, Button> _spawnedPins = new Dictionary<string, Button>();

        private VisualElement _pinContainer;
        private Label _dayLabel;
        private Label _coolerLabel;
        private Button _consultBossButton;
        private Button _deliverBloodButton;

        private void Awake()
        {
            if (_hudDocument == null)
                _hudDocument = GetComponent<UIDocument>();
        }

        private void OnEnable()
        {
            var root = _hudDocument.rootVisualElement;
            if (root == null) return;

            _pinContainer = root.Q<VisualElement>("Container_MapPins");
            _dayLabel = root.Q<Label>("Lbl_DayCounter");
            _coolerLabel = root.Q<Label>("Lbl_BloodCooler");
            _consultBossButton = root.Q<Button>("Btn_ConsultBoss");
            _deliverBloodButton = root.Q<Button>("Btn_DeliverBlood");

            if (_consultBossButton != null)
            {
                _consultBossButton.RegisterCallback<ClickEvent>(HandleConsultBoss);
                _consultBossButton.RegisterCallback<PointerEnterEvent>(HandleHover);
            }

            if (_deliverBloodButton != null)
            {
                _deliverBloodButton.RegisterCallback<ClickEvent>(HandleDeliverBlood);
                _deliverBloodButton.RegisterCallback<PointerEnterEvent>(HandleHover);
            }

            _settingsButton = root.Q<Button>("Btn_OpenSettings");
            if (_settingsButton != null)
            {
                _settingsButton.RegisterCallback<ClickEvent>(evt =>
                {
                    RuntimeManager.PlayOneShot(_buttonClickSound);
                    _settingsView?.Show();
                });
                _settingsButton.RegisterCallback<PointerEnterEvent>(HandleHover);
            }
        }

        private void OnDisable()
        {
            if (_consultBossButton != null)
            {
                _consultBossButton.UnregisterCallback<ClickEvent>(HandleConsultBoss);
                _consultBossButton.UnregisterCallback<PointerEnterEvent>(HandleHover);
            }

            if (_deliverBloodButton != null)
            {
                _deliverBloodButton.UnregisterCallback<ClickEvent>(HandleDeliverBlood);
                _deliverBloodButton.UnregisterCallback<PointerEnterEvent>(HandleHover);
            }
        }

        private void OnDestroy() => _bindings.Dispose();

        private void HandleHover(PointerEnterEvent evt) => RuntimeManager.PlayOneShot(_hoverSound);

        private void HandleConsultBoss(ClickEvent evt)
        {
            RuntimeManager.PlayOneShot(_buttonClickSound);
            OnConsultBossClicked?.Invoke();
        }

        private void HandleDeliverBlood(ClickEvent evt)
        {
            RuntimeManager.PlayOneShot(_buttonClickSound);
            OnDeliverBloodClicked?.Invoke();
        }

        // Programmer Hooks (Inputs)
        public void SetDayDisplay(int currentDay, int totalDays)
        {
            if (_dayLabel != null)
                _dayLabel.text = $"DAY {currentDay} / {totalDays}";
        }

        public void UpdateBloodCooler(Dictionary<BloodType, int> collectedBlood)
        {
            if (_coolerLabel == null) return;

            if (collectedBlood == null || collectedBlood.Count == 0)
            {
                _coolerLabel.text = "COOLER: Empty";
                return;
            }

            var parts = new List<string>();
            foreach (var entry in collectedBlood)
            {
                if (entry.Value > 0)
                    parts.Add($"{entry.Value}x {entry.Key}");
            }

            _coolerLabel.text = parts.Count > 0
                ? $"COOLER: {string.Join(", ", parts)}"
                : "COOLER: Empty";
        }

        public void ClearAllPins()
        {
            _pinContainer?.Clear();
            _spawnedPins.Clear();
        }

        public void SpawnMapPin(string pinId, Vector2 normalizedPos, string labelText, District district, Sprite icon = null)
        {
            if (_pinContainer == null || _mapPinTemplate == null) return;

            TemplateContainer pinInstance = _mapPinTemplate.Instantiate();
            Button pinButton = pinInstance.Q<Button>("PinButton");
            Label pinLabel = pinInstance.Q<Label>("Lbl_PinName");
            VisualElement pinIcon = pinInstance.Q<VisualElement>("Img_PinIcon");

            if (pinLabel != null) pinLabel.text = labelText;
            if (pinIcon != null && icon != null)
                pinIcon.style.backgroundImage = new StyleBackground(icon);

            pinInstance.style.position = Position.Absolute;
            pinInstance.style.left = Length.Percent(normalizedPos.x * 100f);
            pinInstance.style.top = Length.Percent(normalizedPos.y * 100f);

            pinButton.RegisterCallback<PointerEnterEvent>(HandleHover);
            pinButton.RegisterCallback<ClickEvent>(_ =>
            {
                RuntimeManager.PlayOneShot(_pinClickSound);
                OnMapPinClicked?.Invoke(pinId);
            });

            _pinContainer.Add(pinInstance);
            _spawnedPins[pinId] = pinButton;
        }

        public void SetPinStatus(string pinId, NpcStatus status)
        {
            if (!_spawnedPins.TryGetValue(pinId, out Button pinButton)) return;

            bool isAvailable = status == NpcStatus.Available;
            pinButton.SetEnabled(isAvailable);
            pinButton.style.opacity = isAvailable ? 1f : 0.45f;
        }

        public void Unbind() => _bindings.Clear();

        [ContextMenu("Test Spawn 3 Map Pins")]
        private void TestSpawnPins()
        {
            ClearAllPins();
            SetDayDisplay(1, 3);
            UpdateBloodCooler(new Dictionary<BloodType, int>
            {
                { BloodType.Charmer, 2 },
                { BloodType.Techie, 1 }
            });

            SpawnMapPin("npc_1", new Vector2(0.25f, 0.40f), "Velvet Club", District.Entertainment);
            SpawnMapPin("npc_2", new Vector2(0.55f, 0.65f), "Tech Campus", District.Business);
            SpawnMapPin("npc_3", new Vector2(0.75f, 0.30f), "Old Suburbs", District.Suburbia);
        }
    }
}
