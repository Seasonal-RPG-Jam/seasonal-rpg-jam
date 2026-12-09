using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using FMODUnity;
using VampireService.Core;
using VampireService.Data;
using VampireService.Data.Enums;

namespace VampireService.UI
{
    public class AgentDockView : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private UIDocument _hudDocument;
        [SerializeField] private VisualTreeAsset _agentCardTemplate;

        [Header("FMOD Audio")]
        [SerializeField] private EventReference _hoverSound;
        [SerializeField] private EventReference _selectAgentSound;
        [SerializeField] private EventReference _upgradeStatSound;

        // Programmer Hooks (Outputs)
        public event Action<string> OnAgentCardClicked;
        public event Action<string, StatKind> OnStatUpgradeClicked;

        private readonly DisposableBag _bindings = new DisposableBag();

        private class CardWidgets
        {
            public Button CardButton;
            public Label NameLabel;
            public Label NewHireBadge;
            public VisualElement Portrait;
            public Label StatusLabel;
            public Label HpLabel;
            public Label AtkLabel;
            public Label DefLabel;
            public Button UpgradeHpBtn;
            public Button UpgradeAtkBtn;
            public Button UpgradeDefBtn;
        }

        private VisualElement _dockContainer;
        private readonly Dictionary<string, CardWidgets> _cards = new Dictionary<string, CardWidgets>();
        private string _selectedAgentId;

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
                _dockContainer = root.Q<VisualElement>("AgentDock");
            }
        }

        private void OnDestroy() => _bindings.Dispose();

        // Programmer Hooks (Inputs)
        public void ClearRoster()
        {
            _dockContainer?.Clear();
            _cards.Clear();
            _selectedAgentId = null;
        }

        public void AddAgentCard(string agentId, string agentName, Sprite portrait, bool isNewHire, CombatStats stats)
        {
            if (_dockContainer == null || _agentCardTemplate == null) return;

            TemplateContainer instance = _agentCardTemplate.Instantiate();
            var widgets = new CardWidgets
            {
                CardButton = instance.Q<Button>("AgentCardRoot"),
                NameLabel = instance.Q<Label>("Lbl_AgentName"),
                NewHireBadge = instance.Q<Label>("Lbl_NewHireTag"),
                Portrait = instance.Q<VisualElement>("Img_AgentPortrait"),
                StatusLabel = instance.Q<Label>("Lbl_AgentStatus"),
                HpLabel = instance.Q<Label>("Lbl_Stat0"),
                AtkLabel = instance.Q<Label>("Lbl_Stat1"),
                DefLabel = instance.Q<Label>("Lbl_Stat2"),
                UpgradeHpBtn = instance.Q<Button>("Btn_UpgradeStat0"),
                UpgradeAtkBtn = instance.Q<Button>("Btn_UpgradeStat1"),
                UpgradeDefBtn = instance.Q<Button>("Btn_UpgradeStat2")
            };

            widgets.NameLabel.text = agentName;
            widgets.NewHireBadge.style.display = isNewHire ? DisplayStyle.Flex : DisplayStyle.None;

            if (portrait != null)
                widgets.Portrait.style.backgroundImage = new StyleBackground(portrait);

            ApplyStatsToLabels(widgets, stats);
            SetUpgradeButtonsVisible(widgets, false);

            widgets.CardButton.RegisterCallback<PointerEnterEvent>(_ => RuntimeManager.PlayOneShot(_hoverSound));
            widgets.CardButton.RegisterCallback<ClickEvent>(_ =>
            {
                RuntimeManager.PlayOneShot(_selectAgentSound);
                SetSelectedAgent(agentId);
                OnAgentCardClicked?.Invoke(agentId);
            });

            BindUpgradeButton(widgets.UpgradeHpBtn, agentId, StatKind.MaxHp);
            BindUpgradeButton(widgets.UpgradeAtkBtn, agentId, StatKind.Attack);
            BindUpgradeButton(widgets.UpgradeDefBtn, agentId, StatKind.Defense);

            _dockContainer.Add(instance);
            _cards[agentId] = widgets;
        }

        private void BindUpgradeButton(Button btn, string agentId, StatKind statKind)
        {
            if (btn == null) return;
            btn.RegisterCallback<ClickEvent>(evt =>
            {
                evt.StopPropagation();
                RuntimeManager.PlayOneShot(_upgradeStatSound);
                OnStatUpgradeClicked?.Invoke(agentId, statKind);
            });
        }

        public void SetSelectedAgent(string agentId)
        {
            if (!string.IsNullOrEmpty(_selectedAgentId) && _cards.TryGetValue(_selectedAgentId, out var prev))
                prev.CardButton.RemoveFromClassList("agent-card--selected");

            _selectedAgentId = agentId;

            if (!string.IsNullOrEmpty(_selectedAgentId) && _cards.TryGetValue(_selectedAgentId, out var current))
                current.CardButton.AddToClassList("agent-card--selected");
        }

        public void UpdateAgentPortrait(string agentId, Sprite portrait)
        {
            if (_cards.TryGetValue(agentId, out var widgets) && portrait != null)
                widgets.Portrait.style.backgroundImage = new StyleBackground(portrait);
        }

        public void UpdateAgentStatus(string agentId, string statusText, bool isAvailable)
        {
            if (!_cards.TryGetValue(agentId, out var widgets)) return;

            widgets.StatusLabel.text = statusText;
            widgets.StatusLabel.style.color = isAvailable
                ? new StyleColor(new Color(0.43f, 0.84f, 0.55f))
                : new StyleColor(new Color(0.90f, 0.40f, 0.40f));

            widgets.CardButton.SetEnabled(isAvailable);
        }

        public void UpdateAgentStats(string agentId, CombatStats stats)
        {
            if (_cards.TryGetValue(agentId, out var widgets))
                ApplyStatsToLabels(widgets, stats);
        }

        public void SetUpgradeMode(bool showUpgradeButtons)
        {
            foreach (var widgets in _cards.Values)
                SetUpgradeButtonsVisible(widgets, showUpgradeButtons);
        }

        public void Unbind() => _bindings.Clear();

        private void ApplyStatsToLabels(CardWidgets widgets, CombatStats stats)
        {
            widgets.HpLabel.text = $"HP: {stats.Get(StatKind.MaxHp)}";
            widgets.AtkLabel.text = $"ATK: {stats.Get(StatKind.Attack)}";
            widgets.DefLabel.text = $"DEF: {stats.Get(StatKind.Defense)}";
        }

        private void SetUpgradeButtonsVisible(CardWidgets widgets, bool visible)
        {
            DisplayStyle display = visible ? DisplayStyle.Flex : DisplayStyle.None;
            widgets.UpgradeHpBtn.style.display = display;
            widgets.UpgradeAtkBtn.style.display = display;
            widgets.UpgradeDefBtn.style.display = display;
        }

        [ContextMenu("Test Spawn 4 Agents")]
        private void TestSpawnAgents()
        {
            ClearRoster();
            AddAgentCard("agent_1", "Carmilla", null, false, new CombatStats(12, 6, 4));
            AddAgentCard("agent_2", "Orlok", null, false, new CombatStats(18, 9, 7));
            AddAgentCard("agent_3", "Lestat", null, false, new CombatStats(10, 8, 3));
            AddAgentCard("agent_4", "Toby", null, true, new CombatStats(8, 3, 2));
            UpdateAgentStatus("agent_1", "READY", true);
            UpdateAgentStatus("agent_2", "ON MISSION", false);
            UpdateAgentStatus("agent_3", "READY", true);
            UpdateAgentStatus("agent_4", "READY", true);
        }
    }
}
