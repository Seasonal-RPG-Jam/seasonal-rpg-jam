using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using VampireService.Data;
using VampireService.Data.Enums;

namespace VampireService.UI
{
    public class ShiftLoopController : MonoBehaviour
    {
        [Header("Scene References")]
        [SerializeField] private UIDocument _hudDocument;
        [SerializeField] private GameMapView _mapView;
        [SerializeField] private AgentDockView _agentDockView;
        [SerializeField] private RightInspectorController _inspector;
        [SerializeField] private RiddleCardPresenter _riddlePresenter;
        [SerializeField] private NpcCardView _npcCardView;
        [SerializeField] private BossNpcView _bossView;
        [SerializeField] private TutorialDirector _tutorialDirector;

        [Header("Flow")]
        [SerializeField] private bool _startAtOnboarding = true;
        [SerializeField] private Sprite _overlordPortrait;


        [Header("Riddle Quotas (Index 0 = Day 1)")]
        [SerializeField] private List<DailyRiddleQuota> _dailyQuotas = new List<DailyRiddleQuota>();

        [Serializable]
        public class DailyRiddleQuota
        {
            public List<TargetDefinitionSO> RequiredTargets = new List<TargetDefinitionSO>();
        }

        private int _stageIndex;
        private readonly HashSet<String> _remainingTargetIds = new HashSet<string>();
        private readonly Dictionary<District, int> _activeByDistrict = new Dictionary<District, int>();
        private readonly Dictionary<BloodType, int> _collectedBlood = new Dictionary<BloodType, int>();

        private const int TotalDays = 3;
        private int _totalCorrectCount;
        private readonly HashSet<string> _neededToday = new HashSet<string>();

        private void Awake()
        {
            if (_hudDocument == null)
                _hudDocument = GetComponent<UIDocument>();

            if (_tutorialDirector == null)
                _tutorialDirector = GetComponent<TutorialDirector>();
        }

        private void OnEnable()
        {
            if (_npcCardView != null)
                _npcCardView.OnDispatchClicked += HandleTargetDispatched;

            if (_bossView != null)
                _bossView.OnContinueClicked += HandleBossContinue;
        }

        private void OnDisable()
        {
            if (_npcCardView != null)
                _npcCardView.OnDispatchClicked -= HandleTargetDispatched;

            if (_bossView != null)
                _bossView.OnContinueClicked -= HandleBossContinue;
        }

        private void Start()
        {
            _mapView?.UpdateBloodCooler(_collectedBlood);

            if (_startAtOnboarding)
            {
                _stageIndex = 0;
                _mapView?.SetLinearStage(_stageIndex);
                PrepareDayData(1);
                _tutorialDirector?.StartTutorial();
            }
            else
            {
                EnterDayStage(1);
            }
        }

        private void EnterDayStage(int dayNumber)
        {
            _stageIndex = (dayNumber * 2) - 1;
            _mapView?.SetLinearStage(_stageIndex);
            PrepareDayData(dayNumber);

            _hudDocument?.rootVisualElement?.Q<VisualElement>("img_CityMap")?.Focus();
        }

        public void PrepareDayData(int dayNumber)
        {
            _neededToday.Clear();
            int quotaIndex = dayNumber - 1;
            if (quotaIndex >= 0 && quotaIndex < _dailyQuotas.Count && _dailyQuotas[quotaIndex] != null)
            {
                foreach (TargetDefinitionSO reqTarget in _dailyQuotas[quotaIndex].RequiredTargets)
                {
                    if (reqTarget != null && !string.IsNullOrEmpty(reqTarget.NpcId))
                        _neededToday.Add(reqTarget.NpcId);
                }
            }

            List<TargetDefinitionSO> reqs = (quotaIndex >= 0 && quotaIndex < _dailyQuotas.Count && _dailyQuotas[quotaIndex] != null)
            ? _dailyQuotas[quotaIndex].RequiredTargets
            : null;

            _mapView?.SpawnTargetsForDay(dayNumber, reqs);
            _agentDockView?.SpawnAgentsForDay(dayNumber);
            RefreshDistrictCountsForDay(dayNumber);
        }

        public void CompleteTutorialDispatch(string npcId, string agentId)
        {
            if (!string.IsNullOrEmpty(npcId))
                _mapView?.SetPinStatus(npcId, NpcStatus.Drained);

            if (!string.IsNullOrEmpty(agentId))
            {
                _agentDockView?.UpdateAgentStatus(agentId, "ON MISSION", isAvailable: false);
                _agentDockView?.SetSelectedAgent(null);
            }

            _inspector?.ShowDistrictOverview();
            HandleTargetDispatched(npcId);
        }

        private void HandleTargetDispatched(string npcId)
        {
            if (!_remainingTargetIds.Remove(npcId))
                return;

            if (_mapView != null && _mapView.TryGetTarget(npcId, out TargetDefinitionSO target))
            {
                _collectedBlood.TryGetValue(target.BloodType, out int current);
                _collectedBlood[target.BloodType] = current + 1;
                _mapView.UpdateBloodCooler(_collectedBlood);

                if (_activeByDistrict.TryGetValue(target.District, out int distCount))
                {
                    int updated = Mathf.Max(0, distCount - 1);
                    _activeByDistrict[target.District] = updated;
                    _inspector?.SetDistrictSummary  (target.District, $"Targets active: {updated}");
                }

                if (_neededToday.Remove(target.NpcId))
                    _totalCorrectCount++;
            }

            _riddlePresenter?.AdvanceToNextTarget();

            if (_remainingTargetIds.Count == 0)
            {
                _stageIndex = Mathf.Min(6, _stageIndex + 1);
                _mapView?.SetLinearStage(_stageIndex);

                int completedDay = _stageIndex / 2;
                int totalVials = GetTotalVials();
                _bossView?.ShowDayEvaluation(
                    true,
                    $"DAY {completedDay} COMPLETE",
                    totalVials,
                    $"Shift completed. Total vials collected: {totalVials}",
                    _overlordPortrait
                );
                _hudDocument?.rootVisualElement?.Q<Button>("Btn_BossContinue")?.Focus();
            }
        }

        private void HandleBossContinue()
        {
            int nextDay = (_stageIndex / 2) + 1;

            if (nextDay <= TotalDays)
            {
                EnterDayStage(nextDay);
                return;
            }

            _bossView?.ShowEnding(
                DetermineEnding(_totalCorrectCount),
                "SHIFT CYCLE COMPLETE",
                $"Correct blood collected: {_totalCorrectCount} vials.",
                _overlordPortrait
            );
        }

        private EndingType DetermineEnding(int totalCorrect)
            {
                if (totalCorrect >= 7) return EndingType.Good;
                if (totalCorrect >= 3) return EndingType.Neutral;
                return EndingType.Bad;
            }

        private void RefreshDistrictCountsForDay(int dayNumber)
        {
            _remainingTargetIds.Clear();
            _activeByDistrict.Clear();

            foreach (District d in Enum.GetValues(typeof(District)))
                _activeByDistrict[d] = 0;

            if (_mapView != null)
            {
                foreach (TargetDefinitionSO target in _mapView.ActiveTargets)
                {
                    if (target == null) continue;

                    _remainingTargetIds.Add(target.NpcId);
                    _activeByDistrict[target.District] = _activeByDistrict[target.District] + 1;
                }
            }

            foreach (District d in Enum.GetValues(typeof(District)))
                _inspector?.SetDistrictSummary(d, $"Targets active: {_activeByDistrict[d]}");
        }

        private int GetTotalVials()
        {
            int total = 0;
            foreach (var entry in _collectedBlood)
                total += entry.Value;

            return total;
        }
    }
}
