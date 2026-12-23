using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using FMODUnity;
using VampireService.Core;
using VampireService.Data;
using VampireService.Data.Enums;
using UnityEngine.PlayerLoop;

namespace VampireService.UI
{
    public class GameMapView : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private UIDocument _hudDocument;
        [SerializeField] private VisualTreeAsset _mapPinTemplate;
        [SerializeField] private SettingsView _settingsView;

        [Header("Initial Targets")]
        [SerializeField] private bool _spawnTargetsOnStart = true;
        [SerializeField] private int _startingDay = 1;
        [SerializeField] private int _totalDays = 3;
        [SerializeField] private List<TargetDefinitionSO> _initialTargets = new List<TargetDefinitionSO>();

        [Header("FMOD Audio")]
        [SerializeField] private EventReference _hoverSound;
        [SerializeField] private EventReference _pinClickSound;
        [SerializeField] private EventReference _buttonClickSound;

        [Header("Map Cursor (Keyboard & Gamepad)")]
        [SerializeField] private float _cursorStepPixels = 32f;
        [SerializeField] private float _scrollEdgeMargin = 64f;
        [SerializeField] private float _pinSelectRadius = 36f;

        [Header("Map Horizontal Pan")]
        [SerializeField] private float _wheelPanSpeed = 48f;
        [SerializeField] private float _shoulderPanStep = 160f;

        [Header("Map Spawn Counts")]
        [SerializeField] private int _minTargetsPerDay = 10;
        [SerializeField] private int _maxTargetsPerDay = 15;

        [Header("Blood Cooler Icons")]
        [SerializeField] private Sprite _charmerBloodIcon;
        [SerializeField] private Sprite _techieBloodIcon;
        [SerializeField] private Sprite _bruteBloodIcon;

        private VisualElement _charmerIconEl;
        private VisualElement _techieIconEl;
        private VisualElement _bruteIconEl;
        private Label _charmerCountLabel;
        private Label _techieCountLabel;
        private Label _bruteCountLabel;



        public event Action<string> OnMapPinClicked;
        public event Action OnConsultBossClicked;
        public event Action OnDeliverBloodClicked;

        private readonly DisposableBag _bindings = new DisposableBag();
        private readonly Dictionary<string, Button> _spawnedPins = new Dictionary<string, Button>();
        private readonly Dictionary<string, TargetDefinitionSO> _targetsById =
            new Dictionary<string, TargetDefinitionSO>();

        private ScrollView _mapScroll;
        private VisualElement _cityMap;
        private VisualElement _crosshairLineX;
        private VisualElement _crosshairLineY;
        private VisualElement _crosshairBox;
        private Label _coordXLabel;
        private Label _coordYLabel;
        private Label _clockLabel;

        private VisualElement _pinContainer;
        private Label _dayLabel;
        private Label _coolerLabel;
        private Button _consultBossButton;
        private Button _deliverBloodButton;
        private Button _settingsButton;
        private Button _quitButton;

        private Vector2 _cursorPos;
        private bool _cursorInitialized;
        private string _hoveredPinId;

        private int _lastSecond = -1;

        private string _selectedPinId;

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
            _settingsButton = root.Q<Button>("Btn_OpenSettings");
            _quitButton = root.Q<Button>("Btn_QuitGame");

            _mapScroll = root.Q<ScrollView>("MapScroll");
            _cityMap = root.Q<VisualElement>("img_CityMap");
            _crosshairLineX = root.Q<VisualElement>("CrosshairLineX");
            _crosshairLineY = root.Q<VisualElement>("CrosshairLineY");
            _crosshairBox = root.Q<VisualElement>("CrosshairBox");
            _coordXLabel = root.Q<Label>("Lbl_Coord_X");
            _coordYLabel = root.Q<Label>("Lbl_Coord_Y");

            _clockLabel = root.Q<Label>("Lbl_Time");

            _charmerIconEl = root.Q<VisualElement>("Icon_BloodCharmer");
            _techieIconEl = root.Q<VisualElement>("Icon_BloodTechie");
            _bruteIconEl = root.Q<VisualElement>("Icon_BloodBrute");

            _charmerCountLabel = root.Q<Label>("Lbl_BloodCharmer");
            _techieCountLabel = root.Q<Label>("Lbl_BloodTechie");
            _bruteCountLabel = root.Q<Label>("Lbl_BloodBrute");

            if (_charmerIconEl != null && _charmerBloodIcon != null)
                _charmerIconEl.style.backgroundImage = new StyleBackground(_charmerBloodIcon);
            if (_techieIconEl != null && _techieBloodIcon != null)
                _techieIconEl.style.backgroundImage = new StyleBackground(_techieBloodIcon);
            if (_bruteIconEl != null && _bruteBloodIcon != null)
                _bruteIconEl.style.backgroundImage = new StyleBackground(_bruteBloodIcon);


            if (_cityMap != null)
            {
                _cityMap.focusable = true;
                _cityMap.RegisterCallback<PointerMoveEvent>(HandleMapPointerMove);
                _cityMap.RegisterCallback<NavigationMoveEvent>(HandleMapNavigationMove);
                _cityMap.RegisterCallback<NavigationSubmitEvent>(HandleMapSubmit);
                _cityMap.RegisterCallback<NavigationCancelEvent>(HandleMapCancel);
                _cityMap.RegisterCallback<GeometryChangedEvent>(HandleMapGeometryChanged);
                _cityMap.RegisterCallback<PointerDownEvent>(HandleMapPointerDown);
                _cityMap.RegisterCallback<KeyDownEvent>(HandleMapKeyDown);
            }

            _mapScroll?.RegisterCallback<WheelEvent>(HandleMapWheel, TrickleDown.TrickleDown);

            if (_quitButton != null)
            {
                _quitButton.RegisterCallback<ClickEvent>(HandleQuitGame);
                _quitButton.RegisterCallback<PointerEnterEvent>(HandleHover);
                _quitButton.RegisterCallback<FocusInEvent>(HandleFocusHover);
            }

            if (_consultBossButton != null)
            {
                _consultBossButton.RegisterCallback<ClickEvent>(HandleConsultBoss);
                _consultBossButton.RegisterCallback<PointerEnterEvent>(HandleHover);
                _consultBossButton.RegisterCallback<FocusInEvent>(HandleFocusHover);
            }

            if (_deliverBloodButton != null)
            {
                _deliverBloodButton.RegisterCallback<ClickEvent>(HandleDeliverBlood);
                _deliverBloodButton.RegisterCallback<PointerEnterEvent>(HandleHover);
                _deliverBloodButton.RegisterCallback<FocusInEvent>(HandleFocusHover);
            }

            if (_settingsButton != null)
            {
                _settingsButton.RegisterCallback<ClickEvent>(HandleOpenSettings);
                _settingsButton.RegisterCallback<PointerEnterEvent>(HandleHover);
                _settingsButton.RegisterCallback<FocusInEvent>(HandleFocusHover);
            }
        }

        private void Update()
        {
            if (_clockLabel == null) return;

            DateTime now = DateTime.Now;
            if (now.Second == _lastSecond) return; 
            _clockLabel.text = DateTime.Now.ToString("h:mm:ss tt");
        }

        private void OnDisable()
        {
            _mapScroll?.UnregisterCallback<WheelEvent>(HandleMapWheel, TrickleDown.TrickleDown);

            if (_cityMap != null)
            {
                _cityMap.UnregisterCallback<GeometryChangedEvent>(HandleMapGeometryChanged);
                _cityMap.UnregisterCallback<PointerMoveEvent>(HandleMapPointerMove);
                _cityMap.UnregisterCallback<NavigationMoveEvent>(HandleMapNavigationMove);
                _cityMap.UnregisterCallback<NavigationSubmitEvent>(HandleMapSubmit);
                _cityMap.UnregisterCallback<NavigationCancelEvent>(HandleMapCancel);
                _cityMap.UnregisterCallback<PointerDownEvent>(HandleMapPointerDown);
                _cityMap.UnregisterCallback<KeyDownEvent>(HandleMapKeyDown);
            }

            if (_quitButton != null)
            {
                _quitButton.UnregisterCallback<ClickEvent>(HandleQuitGame);
                _quitButton.UnregisterCallback<PointerEnterEvent>(HandleHover);
                _quitButton.UnregisterCallback<FocusInEvent>(HandleFocusHover);
            }

            if (_consultBossButton != null)
            {
                _consultBossButton.UnregisterCallback<ClickEvent>(HandleConsultBoss);
                _consultBossButton.UnregisterCallback<PointerEnterEvent>(HandleHover);
                _consultBossButton.UnregisterCallback<FocusInEvent>(HandleFocusHover);
            }

            if (_deliverBloodButton != null)
            {
                _deliverBloodButton.UnregisterCallback<ClickEvent>(HandleDeliverBlood);
                _deliverBloodButton.UnregisterCallback<PointerEnterEvent>(HandleHover);
                _deliverBloodButton.UnregisterCallback<FocusInEvent>(HandleFocusHover);
            }

            if (_settingsButton != null)
            {
                _settingsButton.UnregisterCallback<ClickEvent>(HandleOpenSettings);
                _settingsButton.UnregisterCallback<PointerEnterEvent>(HandleHover);
                _settingsButton.UnregisterCallback<FocusInEvent>(HandleFocusHover);
            }
        }

        private void Start()
        {
            if (_spawnTargetsOnStart)
                SpawnTargetsForDay(_startingDay);
        }

        private void OnDestroy() => _bindings.Dispose();

        private void HandleHover(PointerEnterEvent evt) => RuntimeManager.PlayOneShot(_hoverSound);
        private void HandleFocusHover(FocusInEvent evt) => RuntimeManager.PlayOneShot(_hoverSound);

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

        private void HandleOpenSettings(ClickEvent evt)
        {
            RuntimeManager.PlayOneShot(_buttonClickSound);
            _settingsView?.Show();
        }

   
        public void SpawnTargetsForDay(int dayNumber, IEnumerable<TargetDefinitionSO> requiredTargets = null)
        {
            ClearAllPins();
            _targetsById.Clear();
            SetDayDisplay(dayNumber, _totalDays);

            var selected = new List<TargetDefinitionSO>();
            var usedIds = new HashSet<string>();

            if (requiredTargets != null)
            {
                foreach (TargetDefinitionSO req in requiredTargets)
                {
                    if (req == null || string.IsNullOrEmpty(req.NpcId)) continue;
                    if (usedIds.Add(req.NpcId))
                        selected.Add(req);
                }
            }

            var decoyPool = new List<TargetDefinitionSO>();
            foreach (TargetDefinitionSO candidate in _initialTargets)
            {
                if (candidate == null || string.IsNullOrEmpty(candidate.NpcId)) continue;
                if (!usedIds.Contains(candidate.NpcId))
                    decoyPool.Add(candidate);
            }

            int desiredTotal = UnityEngine.Random.Range(_minTargetsPerDay, _maxTargetsPerDay + 1);
            while (selected.Count < desiredTotal && decoyPool.Count > 0)
            {
                int pickIndex = UnityEngine.Random.Range(0, decoyPool.Count);
                TargetDefinitionSO decoy = decoyPool[pickIndex];
                decoyPool.RemoveAt(pickIndex);

                if (usedIds.Add(decoy.NpcId))
                    selected.Add(decoy);
            }

            foreach (TargetDefinitionSO target in selected)
            {
                _targetsById[target.NpcId] = target;
                SpawnMapPin(
                    target.NpcId,
                    target.NormalizedMapPosition,
                    target.NpcName,
                    target.District,
                    target.GetPinSprite()
                );
                SetPinStatus(target.NpcId, NpcStatus.Available);
            }
        }

        public bool TryGetTarget(string npcId, out TargetDefinitionSO target)
        {
            return _targetsById.TryGetValue(npcId, out target);
        }

        public IEnumerable<TargetDefinitionSO> ActiveTargets => _targetsById.Values;

        public void SetDayDisplay(int currentDay, int totalDays)
        {
            if (_dayLabel != null)
                _dayLabel.text = $"DAY {currentDay} / {totalDays}";
        }

        public void UpdateBloodCooler(Dictionary<BloodType, int> collectedBlood)
        {
            int charmer = 0, techie = 0, brute = 0;

            if (collectedBlood != null)
            {
                collectedBlood.TryGetValue(BloodType.Charmer, out charmer);
                collectedBlood.TryGetValue(BloodType.Techie, out techie);
                collectedBlood.TryGetValue(BloodType.Brute, out brute);
            }

            ApplyBloodSlot(_charmerIconEl, _charmerCountLabel, charmer);
            ApplyBloodSlot(_techieIconEl, _techieCountLabel, techie);
            ApplyBloodSlot(_bruteIconEl, _bruteCountLabel, brute);
        }

        private static void ApplyBloodSlot(VisualElement iconEl, Label countLabel, int count)
        {
            if (countLabel != null)
                countLabel.text = count.ToString();

            if (iconEl != null)
                iconEl.style.opacity = count > 0 ? 1f : 0.35f;
        }


        public void ClearAllPins()
        {
            _pinContainer?.Clear();
            _spawnedPins.Clear();
            _selectedPinId = null;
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
            pinButton.RegisterCallback<FocusInEvent>(HandleFocusHover);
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

        private void HandleMapPointerMove(PointerMoveEvent evt)
        {
            SetCursorPosition(evt.localPosition, autoScroll: false);
        }

        private void HandleMapNavigationMove(NavigationMoveEvent evt)
        {
            Vector2 delta = evt.direction switch
            {
                NavigationMoveEvent.Direction.Left => Vector2.left,
                NavigationMoveEvent.Direction.Right => Vector2.right,
                NavigationMoveEvent.Direction.Up => Vector2.down,
                NavigationMoveEvent.Direction.Down => Vector2.up,
                _ => Vector2.zero
            };

            if (delta == Vector2.zero) return;

            evt.StopPropagation();
            EnsureCursorInitialized();
            SetCursorPosition(_cursorPos + delta * _cursorStepPixels, autoScroll: true);
        }

        private void HandleMapSubmit(NavigationSubmitEvent evt)
        {
            if (string.IsNullOrEmpty(_hoveredPinId)) return;
            if (!_spawnedPins.TryGetValue(_hoveredPinId, out Button pin) || !pin.enabledInHierarchy) return;

            evt.StopPropagation();
            RuntimeManager.PlayOneShot(_pinClickSound);
            OnMapPinClicked?.Invoke(_hoveredPinId);
        }

        private void HandleMapCancel(NavigationCancelEvent evt)
        {
            evt.StopPropagation();
            _cityMap?.Blur();
        }

        private void EnsureCursorInitialized()
        {
            if (_cursorInitialized || _cityMap == null) return;
            _cursorPos = new Vector2(_cityMap.resolvedStyle.width * 0.5f, _cityMap.resolvedStyle.height * 0.5f);
            _cursorInitialized = true;
        }

        private void SetCursorPosition(Vector2 rawPos, bool autoScroll)
        {
            if (_cityMap == null) return;

            float mapWidth = _cityMap.resolvedStyle.width;
            float mapHeight = _cityMap.resolvedStyle.height;
            if (mapWidth <= 0f || mapHeight <= 0f) return;

            _cursorInitialized = true;
            _cursorPos = new Vector2(
                Mathf.Clamp(rawPos.x, 0f, mapWidth),
                Mathf.Clamp(rawPos.y, 0f, mapHeight)
            );

            if (_crosshairLineX != null) _crosshairLineX.style.left = _cursorPos.x;
            if (_crosshairLineY != null) _crosshairLineY.style.top = _cursorPos.y;
            if (_crosshairBox != null)
            {
                _crosshairBox.style.left = _cursorPos.x;
                _crosshairBox.style.top = _cursorPos.y;
            }

            if (_coordXLabel != null) _coordXLabel.text = $"X: {_cursorPos.x / mapWidth:0.00}";
            if (_coordYLabel != null) _coordYLabel.text = $"Y: {_cursorPos.y / mapHeight:0.00}";

            UpdateHoveredPin();

            if (autoScroll && _mapScroll != null)
                KeepCursorInViewport(mapWidth, mapHeight);
        }

        private void UpdateHoveredPin()
        {
            string closestId = null;
            float bestDistSq = _pinSelectRadius * _pinSelectRadius;

            foreach (var kvp in _spawnedPins)
            {
                if (kvp.Value == null || !kvp.Value.enabledInHierarchy) continue;

                Vector2 pinCenter = _cityMap.WorldToLocal(kvp.Value.worldBound.center);
                float distSq = (pinCenter - _cursorPos).sqrMagnitude;
                if (distSq <= bestDistSq)
                {
                    bestDistSq = distSq;
                    closestId = kvp.Key;
                }
            }

            if (closestId != _hoveredPinId)
            {
                _hoveredPinId = closestId;
                if (!string.IsNullOrEmpty(_hoveredPinId))
                    RuntimeManager.PlayOneShot(_hoverSound);
            }
        }

        private void KeepCursorInViewport(float mapWidth, float mapHeight)
        {
            float viewW = _mapScroll.contentViewport.resolvedStyle.width;
            float viewH = _mapScroll.contentViewport.resolvedStyle.height;
            Vector2 offset = _mapScroll.scrollOffset;

            if (_cursorPos.x < offset.x + _scrollEdgeMargin)
                offset.x = _cursorPos.x - _scrollEdgeMargin;
            else if (_cursorPos.x > offset.x + viewW - _scrollEdgeMargin)
                offset.x = _cursorPos.x - viewW + _scrollEdgeMargin;

            if (_cursorPos.y < offset.y + _scrollEdgeMargin)
                offset.y = _cursorPos.y - _scrollEdgeMargin;
            else if (_cursorPos.y > offset.y + viewH - _scrollEdgeMargin)
                offset.y = _cursorPos.y - viewH + _scrollEdgeMargin;

            offset.x = Mathf.Clamp(offset.x, 0f, Mathf.Max(0f, mapWidth - viewW));
            offset.y = Mathf.Clamp(offset.y, 0f, Mathf.Max(0f, mapHeight - viewH));
            _mapScroll.scrollOffset = offset;
        }

        private void HandleMapGeometryChanged(GeometryChangedEvent evt)
        {
            if (_cursorInitialized) return;
            if (evt.newRect.width <= 0f || evt.newRect.height <= 0f) return;

            SetCursorPosition(new Vector2(evt.newRect.width * 0.5f, evt.newRect.height * 0.5f), autoScroll: false);
        }

        private void HandleMapPointerDown(PointerDownEvent evt)
        {
            _cityMap?.Focus();
            SetCursorPosition(evt.localPosition, autoScroll: false);
        }

        private void HandleMapWheel(WheelEvent evt)
        {
            if (!evt.shiftKey || _mapScroll == null) return;

            float rawDelta = Mathf.Abs(evt.delta.x) > 0.001f ? evt.delta.x : evt.delta.y;
            if (Mathf.Approximately(rawDelta, 0f)) return;

            evt.StopPropagation();
            PanMapHorizontal(rawDelta * _wheelPanSpeed);
        }

        private void HandleMapKeyDown(KeyDownEvent evt)
        {
            if (evt.keyCode == KeyCode.Q)
            {
                evt.StopPropagation();
                PanMapHorizontal(-_shoulderPanStep);
            }
            else if (evt.keyCode == KeyCode.E)
            {
                evt.StopPropagation();
                PanMapHorizontal(_shoulderPanStep);
            }
        }

        public void PanMapHorizontal(float deltaPixels)
        {
            if (_mapScroll == null || _cityMap == null) return;

            float mapWidth = _cityMap.resolvedStyle.width;
            float viewWidth = _mapScroll.contentViewport.resolvedStyle.width;
            float maxScrollX = Mathf.Max(0f, mapWidth - viewWidth);

            Vector2 offset = _mapScroll.scrollOffset;
            offset.x = Mathf.Clamp(offset.x + deltaPixels, 0f, maxScrollX);
            _mapScroll.scrollOffset = offset;
        }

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

        public void SetLinearStage(int stageIndex)
        {
            var root = _hudDocument.rootVisualElement;
            if (root == null) return;

            for (int i = 0; i <= 6; i++)
            {
                Label tab = root.Q<Label>($"Tab_Stage{i}");
                if (tab == null) continue;

                tab.EnableInClassList("stage-tab--active", i == stageIndex);
                tab.EnableInClassList("stage-tab--done", i < stageIndex);
            }
        }

        public void SetRightPaneSelection(bool hasSelection)
        {
            var root = _hudDocument.rootVisualElement;
            if (root == null) return;

            VisualElement districtInfo = root.Q<VisualElement>("DistrictInfoContent");
            VisualElement selectionInfo = root.Q<VisualElement>("SelectionInfoContent");

            if (districtInfo != null)
                districtInfo.style.display = hasSelection ? DisplayStyle.None : DisplayStyle.Flex;
            if (selectionInfo != null)
                selectionInfo.style.display = hasSelection ? DisplayStyle.Flex : DisplayStyle.None;
        }

        public void SetSelectedPin(string pinId)
        {
            if (!string.IsNullOrEmpty(_selectedPinId) && _spawnedPins.TryGetValue(_selectedPinId, out Button prev))
                prev.RemoveFromClassList("map-pin--selected");

            _selectedPinId = pinId;

            if (!string.IsNullOrEmpty(_selectedPinId) && _spawnedPins.TryGetValue(_selectedPinId, out Button next))
                next.AddToClassList("map-pin--selected");
        }

        private void HandleQuitGame(ClickEvent evt)
        {
            RuntimeManager.PlayOneShot(_buttonClickSound);
            PlayerPrefs.Save();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
