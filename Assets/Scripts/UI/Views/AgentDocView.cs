using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using FMODUnity;
using VampireService.Core;
using VampireService.Data;

namespace VampireService.UI
{
    public class AgentDockView : MonoBehaviour
    {
        public enum StatKind
        {
            MaxHp,
            Attack,
            Defense
        }

        private sealed class AgentCardWidgets
        {
            public Button CardButton;
            public Label NameLabel;
            public Label NewHireBadge;
            public VisualElement Portrait;
            public Label StatusLabel;
            public Label Stat0Label;
            public Label Stat1Label;
            public Label Stat2Label;
            public Button Upgrade0Btn;
            public Button Upgrade1Btn;
            public Button Upgrade2Btn;
        }

        [Header("UI References")]
        [SerializeField] private UIDocument _hudDocument;
        [SerializeField] private VisualTreeAsset _agentCardTemplate;

        [Header("Initial Agents")]
        [SerializeField] private bool _spawnAgentsOnStart = true;
        [SerializeField] private int _startingDay = 1;
        [SerializeField] private List<AgentDefinitionSO> _initialAgents = new List<AgentDefinitionSO>();

        [Header("Debug / Fallback Temp Roster")]
        [SerializeField] private bool _spawnTempAgentsWhenEmpty = true;
        [SerializeField] private int _tempAgentCount = 6;

        [Header("FMOD Audio")]
        [SerializeField] private EventReference _hoverSound;
        [SerializeField] private EventReference _selectAgentSound;
        [SerializeField] private EventReference _upgradeStatSound;


        public event Action<string> OnAgentCardClicked;
        public event Action<string, StatKind> OnStatUpgradeClicked;

        private readonly DisposableBag _bindings = new DisposableBag();
        private readonly Dictionary<string, AgentCardWidgets> _spawnedCards =
            new Dictionary<string, AgentCardWidgets>();
        private readonly Dictionary<string, AgentDefinitionSO> _agentsById =
            new Dictionary<string, AgentDefinitionSO>();

        private VisualElement _dockContainer;
        private string _selectedAgentId;
        private bool _upgradeModeVisible;

        private static readonly string[] TempNames =
        {
            "Carmilla", "Orlok", "Lestat", "Toby",
            "Vespera", "Marek", "Nyx", "Soren", "Lenore", "Cassian"
        };

        private void Awake()
        {
            if (_hudDocument == null)
                _hudDocument = GetComponent<UIDocument>();
        }

        private void OnEnable()
        {
            VisualElement root = _hudDocument.rootVisualElement;
            if (root == null) return;

            _dockContainer = root.Q<VisualElement>("AgentDock");
        }

        private void Start()
        {
            if (!_spawnAgentsOnStart) return;

            int spawned = SpawnAgentsForDay(_startingDay);
            if (spawned == 0 && _spawnTempAgentsWhenEmpty)
                SpawnRandomTempAgents();
        }

        private void OnDestroy() => _bindings.Dispose();

        public int SpawnAgentsForDay(int dayNumber)
        {
            ClearRoster();
            _agentsById.Clear();

            int count = 0;
            foreach (AgentDefinitionSO agent in _initialAgents)
            {
                if (agent == null || agent.DayAvailable > dayNumber) continue;
                if (string.IsNullOrEmpty(agent.AgentId)) continue;

                _agentsById[agent.AgentId] = agent;
                AddAgentCard(
                    agent.AgentId,
                    agent.AgentName,
                    agent.Portrait,
                    agent.IsNewHire,
                    agent.Stats
                );
                UpdateAgentStatus(agent.AgentId, "READY", isAvailable: true);
                count++;
            }

            return count;
        }

        public bool TryGetAgent(string agentId, out AgentDefinitionSO agent)
        {
            return _agentsById.TryGetValue(agentId, out agent);
        }

        public void ClearRoster()
        {
            _dockContainer?.Clear();
            _spawnedCards.Clear();
            _selectedAgentId = null;
        }

        public void AddAgentCard(
            string agentId,
            string agentName,
            Sprite portrait,
            bool isNewHire,
            CombatStats stats
        )
        {
            if (_dockContainer == null || _agentCardTemplate == null || string.IsNullOrEmpty(agentId))
                return;

            TemplateContainer instance = _agentCardTemplate.Instantiate();
            Button cardButton = instance.Q<Button>("AgentCardRoot");
            if (cardButton == null) return;

            var widgets = new AgentCardWidgets
            {
                CardButton = cardButton,
                NameLabel = instance.Q<Label>("Lbl_AgentName"),
                NewHireBadge = instance.Q<Label>("Lbl_NewHireTag"),
                Portrait = instance.Q<VisualElement>("Img_AgentPortrait"),
                StatusLabel = instance.Q<Label>("Lbl_AgentStatus"),
                Stat0Label = instance.Q<Label>("Lbl_Stat0"),
                Stat1Label = instance.Q<Label>("Lbl_Stat1"),
                Stat2Label = instance.Q<Label>("Lbl_Stat2"),
                Upgrade0Btn = instance.Q<Button>("Btn_UpgradeStat0"),
                Upgrade1Btn = instance.Q<Button>("Btn_UpgradeStat1"),
                Upgrade2Btn = instance.Q<Button>("Btn_UpgradeStat2")
            };

            if (widgets.NameLabel != null)
                widgets.NameLabel.text = agentName;

            if (widgets.NewHireBadge != null)
                widgets.NewHireBadge.style.display = isNewHire ? DisplayStyle.Flex : DisplayStyle.None;

            if (widgets.Portrait != null)
            {
                widgets.Portrait.style.backgroundImage = portrait != null
                    ? new StyleBackground(portrait)
                    : StyleKeyword.None;
            }

            ApplyStats(widgets, stats);
            ApplyUpgradeButtonVisibility(widgets, _upgradeModeVisible);

            widgets.CardButton.focusable = true;
            widgets.CardButton.RegisterCallback<PointerEnterEvent>(_ =>
            {
                if (widgets.CardButton.enabledInHierarchy)
                    RuntimeManager.PlayOneShot(_hoverSound);
            });
            widgets.CardButton.RegisterCallback<FocusInEvent>(_ =>
            {
                if (widgets.CardButton.enabledInHierarchy)
                    RuntimeManager.PlayOneShot(_hoverSound);

                _dockContainer?.GetFirstAncestorOfType<ScrollView>()?.ScrollTo(widgets.CardButton);
            });
            widgets.CardButton.RegisterCallback<ClickEvent>(_ =>
            {
                RuntimeManager.PlayOneShot(_selectAgentSound);
                SetSelectedAgent(agentId);
                OnAgentCardClicked?.Invoke(agentId);
            });

            BindUpgradeButton(widgets.Upgrade0Btn, agentId, StatKind.MaxHp);
            BindUpgradeButton(widgets.Upgrade1Btn, agentId, StatKind.Attack);
            BindUpgradeButton(widgets.Upgrade2Btn, agentId, StatKind.Defense);

            _dockContainer.Add(instance);
            _spawnedCards[agentId] = widgets;
        }

        public void UpdateAgentStats(string agentId, CombatStats stats)
        {
            if (!_spawnedCards.TryGetValue(agentId, out AgentCardWidgets widgets))
                return;

            ApplyStats(widgets, stats);
        }

        public void UpdateAgentStatus(string agentId, string statusText, bool isAvailable)
        {
            if (!_spawnedCards.TryGetValue(agentId, out AgentCardWidgets widgets))
                return;

            if (widgets.StatusLabel != null)
                widgets.StatusLabel.text = statusText;

            widgets.CardButton.SetEnabled(isAvailable);
        }

        public void SetSelectedAgent(string agentId)
        {
            _selectedAgentId = agentId;
            foreach (var kvp in _spawnedCards)
            {
                kvp.Value.CardButton.EnableInClassList("agent-card--selected", kvp.Key == _selectedAgentId);
            }
        }

        public void SetUpgradeButtonsVisible(bool visible)
        {
            _upgradeModeVisible = visible;
            foreach (var kvp in _spawnedCards)
            {
                ApplyUpgradeButtonVisibility(kvp.Value, visible);
            }
        }

        public void Unbind() => _bindings.Clear();

        private void BindUpgradeButton(Button btn, string agentId, StatKind statKind)
        {
            if (btn == null) return;

            btn.focusable = true;
            btn.RegisterCallback<PointerEnterEvent>(_ =>
            {
                if (!_hoverSound.IsNull) RuntimeManager.PlayOneShot(_hoverSound);
            });
            btn.RegisterCallback<FocusInEvent>(_ =>
            {
                if (!_hoverSound.IsNull) RuntimeManager.PlayOneShot(_hoverSound);
            });
            btn.RegisterCallback<NavigationSubmitEvent>(evt => evt.StopPropagation());
            btn.RegisterCallback<ClickEvent>(evt =>
            {
                evt.StopPropagation();
                if (!_upgradeStatSound.IsNull) RuntimeManager.PlayOneShot(_upgradeStatSound);
                OnStatUpgradeClicked?.Invoke(agentId, statKind);
            });
        }


        private static void ApplyStats(AgentCardWidgets widgets, CombatStats stats)
        {
            if (widgets.Stat0Label != null) widgets.Stat0Label.text = $"HP: {stats.MaxHp}";
            if (widgets.Stat1Label != null) widgets.Stat1Label.text = $"ATK: {stats.Attack}";
            if (widgets.Stat2Label != null) widgets.Stat2Label.text = $"DEF: {stats.Defense}";
        }


        private static void ApplyUpgradeButtonVisibility(AgentCardWidgets widgets, bool visible)
        {
            DisplayStyle mode = visible ? DisplayStyle.Flex : DisplayStyle.None;
            if (widgets.Upgrade0Btn != null) widgets.Upgrade0Btn.style.display = mode;
            if (widgets.Upgrade1Btn != null) widgets.Upgrade1Btn.style.display = mode;
            if (widgets.Upgrade2Btn != null) widgets.Upgrade2Btn.style.display = mode;
        }

        [ContextMenu("Test Spawn Random Agents")]
        private void SpawnRandomTempAgents()
        {
            ClearRoster();

            int count = Mathf.Max(1, _tempAgentCount);
            for (int i = 0; i < count; i++)
            {
                string id = $"temp_agent_{i + 1}";
                string baseName = TempNames[UnityEngine.Random.Range(0, TempNames.Length)];
                string displayName = $"{baseName} #{i + 1}";
                bool isNewHire = UnityEngine.Random.value < 0.3f;
                bool isAvailable = i == 0 || UnityEngine.Random.value > 0.25f;

                var stats = new CombatStats(
                    UnityEngine.Random.Range(8, 21),
                    UnityEngine.Random.Range(3, 11),
                    UnityEngine.Random.Range(2, 9)
                );

                AddAgentCard(id, displayName, null, isNewHire, stats);
                UpdateAgentStatus(id, isAvailable ? "READY" : "ON MISSION", isAvailable);
            }
        }
    }
}
