using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using VampireService.Data;
using VampireService.Data.Enums;

namespace VampireService.UI
{
    public class RightInspectorController : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private UIDocument _hudDocument;
        [SerializeField] private GameMapView _mapView;
        [SerializeField] private NpcCardView _npcCardView;
        [SerializeField] private AgentDockView _agentDockView;

        private VisualElement _inspectorPane;
        private VisualElement _districtInfo;
        private VisualElement _selectionInfo;
        private VisualElement _npcCardPanel;
        private VisualElement _agentDetailBox;
        private Label _agentDetailTitle;
        private Label _agentDetailBody;
        private Focusable _lastOpener;

        private string _activeNpcId;
        private string _activeAgentId;

        private readonly Dictionary<District, Label> _districtStatusLabels =
            new Dictionary<District, Label>();

        private void Awake()
        {
            if (_hudDocument == null)
                _hudDocument = GetComponent<UIDocument>();
        }

        private void OnEnable()
        {
            VisualElement root = _hudDocument.rootVisualElement;
            if (root == null) return;

            _inspectorPane = root.Q<VisualElement>("InspectorPane");
            _districtInfo = root.Q<VisualElement>("DistrictInfoContent");
            _selectionInfo = root.Q<VisualElement>("SelectionInfoContent");
            _npcCardPanel = root.Q<VisualElement>("NpcCardPanel");

            BuildDistrictBlocks();
            EnsureAgentDetailBox();
            ShowDistrictOverview();

            _inspectorPane?.RegisterCallback<NavigationCancelEvent>(HandleInspectorCancel);

            if (_mapView != null)
                _mapView.OnMapPinClicked += HandleTargetSelected;

            if (_npcCardView != null)
            {
                _npcCardView.OnCloseClicked += HandleSelectionClosed;
                _npcCardView.OnDispatchClicked += HandleDispatchConfirmed;
            }

            if (_agentDockView != null)
                _agentDockView.OnAgentCardClicked += HandleAgentSelected;
        }

        private void OnDisable()
        {
            _inspectorPane?.UnregisterCallback<NavigationCancelEvent>(HandleInspectorCancel);

            if (_mapView != null)
                _mapView.OnMapPinClicked -= HandleTargetSelected;

            if (_npcCardView != null)
            {
                _npcCardView.OnCloseClicked -= HandleSelectionClosed;
                _npcCardView.OnDispatchClicked -= HandleDispatchConfirmed;
            }

            if (_agentDockView != null)
                _agentDockView.OnAgentCardClicked -= HandleAgentSelected;
        }

        public void SetDistrictSummary(District district, string summaryText)
        {
            if (_districtStatusLabels.TryGetValue(district, out Label label))
                label.text = summaryText;
        }

        public void ShowDistrictOverview()
        {
            if (_districtInfo != null) _districtInfo.style.display = DisplayStyle.Flex;
            if (_selectionInfo != null) _selectionInfo.style.display = DisplayStyle.None;
            if (_npcCardPanel != null) _npcCardPanel.style.display = DisplayStyle.None;
            if (_agentDetailBox != null) _agentDetailBox.style.display = DisplayStyle.None;
        }

        private void HandleTargetSelected(string pinId)
        {
            if (_mapView == null || !_mapView.TryGetTarget(pinId, out TargetDefinitionSO target))
                return;

            _lastOpener = _hudDocument.rootVisualElement?.focusController?.focusedElement;
            _activeNpcId = pinId;

            if (_districtInfo != null) _districtInfo.style.display = DisplayStyle.None;
            if (_selectionInfo != null) _selectionInfo.style.display = DisplayStyle.Flex;
            if (_agentDetailBox != null) _agentDetailBox.style.display = DisplayStyle.None;
            if (_npcCardPanel != null) _npcCardPanel.style.display = DisplayStyle.Flex;

            _npcCardView?.ShowNpc(
                target.NpcId,
                target.NpcName,
                target.District,
                target.Portrait,
                target.ClueDescription,
                target.Stats
            );

            TryApplyAssignedAgentToOpenTarget(target);

            Button focusTarget = !string.IsNullOrEmpty(_activeAgentId)
                ? _npcCardPanel?.Q<Button>("Btn_Dispatch")
                : _npcCardPanel?.Q<Button>("Btn_CloseNpcCard");
            focusTarget?.Focus();
        }

        private void HandleAgentSelected(string agentId)
        {
            _activeAgentId = agentId;

            if (!string.IsNullOrEmpty(_activeNpcId) &&
                _mapView != null &&
                _mapView.TryGetTarget(_activeNpcId, out TargetDefinitionSO openTarget))
            {
                TryApplyAssignedAgentToOpenTarget(openTarget);
                _npcCardPanel?.Q<Button>("Btn_Dispatch")?.Focus();
                return;
            }

            _lastOpener = _hudDocument.rootVisualElement?.focusController?.focusedElement;

            if (_districtInfo != null) _districtInfo.style.display = DisplayStyle.None;
            if (_selectionInfo != null) _selectionInfo.style.display = DisplayStyle.Flex;
            if (_npcCardPanel != null) _npcCardPanel.style.display = DisplayStyle.None;
            if (_agentDetailBox != null) _agentDetailBox.style.display = DisplayStyle.Flex;

            if (_agentDockView != null && _agentDockView.TryGetAgent(agentId, out AgentDefinitionSO agent))
            {
                if (_agentDetailTitle != null) _agentDetailTitle.text = agent.AgentName.ToUpper();
                if (_agentDetailBody != null)
                {
                    _agentDetailBody.text =
                        $"Specialty: {agent.Specialty}\n" +
                        $"HP: {agent.Stats.MaxHp}  ATK: {agent.Stats.Attack}  DEF: {agent.Stats.Defense}\n\n" +
                        "Select a target pin on the map to dispatch.";
                }
            }
            else
            {
                if (_agentDetailTitle != null) _agentDetailTitle.text = agentId.ToUpper();
                if (_agentDetailBody != null)
                    _agentDetailBody.text = "Select a target pin on the map to dispatch.";
            }
        }

        private void TryApplyAssignedAgentToOpenTarget(TargetDefinitionSO target)
        {
            if (string.IsNullOrEmpty(_activeAgentId) || _npcCardView == null || _agentDockView == null)
                return;

            if (!_agentDockView.TryGetAgent(_activeAgentId, out AgentDefinitionSO agent))
                return;

            Matchup matchup = EvaluateMatchup(agent.Specialty, target.BloodType);
            _npcCardView.SetAssignedAgent(agent.AgentName, matchup);
        }

        private static Matchup EvaluateMatchup(BloodType agentSpecialty, BloodType targetBlood)
        {
            if (agentSpecialty == targetBlood)
                return Matchup.Advantage;

            bool disadvantage =
                (agentSpecialty == BloodType.Charmer && targetBlood == BloodType.Brute) ||
                (agentSpecialty == BloodType.Brute && targetBlood == BloodType.Techie) ||
                (agentSpecialty == BloodType.Techie && targetBlood == BloodType.Charmer);

            return disadvantage ? Matchup.Disadvantage : Matchup.Neutral;
        }

        private void HandleDispatchConfirmed(string npcId)
        {
            if (string.IsNullOrEmpty(_activeAgentId))
                return;

            _mapView?.SetPinStatus(npcId, NpcStatus.Drained);
            _agentDockView?.UpdateAgentStatus(_activeAgentId, "ON MISSION", isAvailable: false);
            _agentDockView?.SetSelectedAgent(null);

            _activeNpcId = null;
            _activeAgentId = null;

            ShowDistrictOverview();
            RestoreFallbackFocus();
        }

        private void HandleSelectionClosed()
        {
            _activeNpcId = null;
            ShowDistrictOverview();
            RestoreFallbackFocus();
        }

        private void HandleInspectorCancel(NavigationCancelEvent evt)
        {
            if (_selectionInfo == null || _selectionInfo.style.display == DisplayStyle.None)
                return;

            evt.StopPropagation();
            _activeNpcId = null;
            ShowDistrictOverview();
            RestoreFallbackFocus();
        }

        private void RestoreFallbackFocus()
        {
            if (_lastOpener is VisualElement ve && ve.enabledInHierarchy)
                ve.Focus();
            else
                _hudDocument.rootVisualElement?.Q<VisualElement>("img_CityMap")?.Focus();

            _lastOpener = null;
        }

        private void BuildDistrictBlocks()
        {
            if (_districtInfo == null) return;
            _districtInfo.Clear();
            _districtStatusLabels.Clear();

            foreach (District district in Enum.GetValues(typeof(District)))
            {
                var block = new VisualElement();
                block.AddToClassList("district-block");

                var title = new Label(district.ToString().ToUpper());
                title.AddToClassList("district-block-title");

                var status = new Label("Targets active: --");
                status.AddToClassList("district-block-status");

                block.Add(title);
                block.Add(status);
                _districtInfo.Add(block);
                _districtStatusLabels[district] = status;
            }
        }

        private void EnsureAgentDetailBox()
        {
            if (_selectionInfo == null || _agentDetailBox != null) return;

            _agentDetailBox = new VisualElement();
            _agentDetailBox.AddToClassList("district-block");
            _agentDetailTitle = new Label();
            _agentDetailTitle.AddToClassList("district-block-title");
            _agentDetailBody = new Label();
            _agentDetailBody.AddToClassList("district-block-status");
            _agentDetailBox.Add(_agentDetailTitle);
            _agentDetailBox.Add(_agentDetailBody);
            _selectionInfo.Add(_agentDetailBox);
        }
    }
}