using System;
using UnityEngine;
using UnityEngine.UIElements;
using VampireService.Core;
using VampireService.Data.Enums;
using VampireService.Model;
using VampireService.Presentation;
using Yarn.Unity;

namespace VampireService.UI
{
    public class TutorialDirector : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private UIDocument _hudDocument;
        [SerializeField] private DialogueRunner _dialogueRunner;
        [SerializeField] private GameMapView _mapView;
        [SerializeField] private NpcCardView _npcCardView;
        [SerializeField] private RightInspectorController _inspector;
        [SerializeField] private GameBootstrap _bootstrap;
        [SerializeField] private BattlePresenter _battlePresenter;
        [SerializeField] private RiddleCardPresenter _riddlePresenter;
        private VisualElement _highlightedPane;

        private IVisualElementScheduledItem _pulseTask;


        private void Awake()
        {
            if (_hudDocument == null)
                _hudDocument = GetComponent<UIDocument>();
            if (_dialogueRunner == null)
                _dialogueRunner = GetComponent<DialogueRunner>();
        }

        private void OnEnable()
        {
            if (_dialogueRunner != null)
                _dialogueRunner.onDialogueComplete.AddListener(HandleTutorialComplete);

            SetWorkspaceVisible(false);
        }

        private void OnDisable()
        {
            if (_dialogueRunner != null)
                _dialogueRunner.onDialogueComplete.RemoveListener(HandleTutorialComplete);
        }

        [YarnCommand("tut_highlight")]
        public void HighlightPane(string paneName)
        {
            ClearHighlight();
            SetWorkspaceVisible(true);

            VisualElement root = _hudDocument?.rootVisualElement;
            if (root == null) return;

            _highlightedPane = root.Q<VisualElement>(paneName);
            _highlightedPane?.AddToClassList("tutorial-highlight");
           
            if (_highlightedPane != null)
            {
                _pulseTask = _highlightedPane.schedule.Execute(() =>
                {
                    _highlightedPane?.ToggleInClassList("tutorial-highlight--pulse");
                }).Every(350);
            }
        }

        [YarnCommand("tut_show_map")]
        public void ShowMapTargets()
        {
            HighlightPane("MapLayer");
        }

        [YarnCommand("tut_inspect_dogwalker")]
        public void InspectDogWalker()
        {
            HighlightPane("InspectorPane");

            NpcInstance dogWalker = FindDogWalker();
            if (dogWalker == null || _npcCardView == null) return;

            var arch = dogWalker.Archetype;
            _mapView?.SetRightPaneSelection(true);
            _npcCardView.ShowNpc(
                MapPresenter.PinId(dogWalker),
                arch.DisplayName,
                arch.District,
                arch.Icon,
                arch.Description,
                dogWalker.Stats
            );
        }

        [YarnCommand("tut_show_agents")]
        public void ShowDayAgents()
        {
            HighlightPane("AgentsPane");
        }

        [YarnCommand("tut_resolve_dogwalker")]
        public async YarnTask ResolveScriptedDogWalker()
        {
            ClearHighlight();

            if (_bootstrap == null || _bootstrap.Flow == null) return;

            var dayController = _bootstrap.Days;
            var day = _bootstrap.Flow.CurrentDay;
            var run = _bootstrap.Flow.Run;
            if (dayController == null || day == null || run == null) return;

            NpcInstance dogWalker = FindDogWalker();
            AgentState techie = null;
            foreach (var agent in run.Agents)
            {
                if (agent.Specialty == BloodType.Techie && agent.CanBeDispatched)
                {
                    techie = agent;
                    break;
                }
            }

            if (dogWalker != null && techie != null)
            {
                _npcCardView?.Hide();
                _inspector?.ShowDistrictOverview();

                dayController.Dispatch(techie, dogWalker);

                // Wait for BattleModal playback & CONTINUE click before resuming dialogue
                while (_battlePresenter != null && _battlePresenter.IsPlaying)
                {
                    await YarnTask.Yield();
                }

                _riddlePresenter?.AdvanceToNextTarget();
            }
        }


        private NpcInstance FindDogWalker()
        {
            var day = _bootstrap?.Flow?.CurrentDay;
            if (day == null) return null;

            foreach (var npc in day.AvailableNpcs)
            {
                if (npc.Archetype.DisplayName.IndexOf("Dog Walker", StringComparison.OrdinalIgnoreCase) >= 0)
                    return npc;
            }
            return null;
        }

        private void HandleTutorialComplete()
        {
            ClearHighlight();
            SetWorkspaceVisible(true);
            _mapView?.SetLinearStage(1);
            _hudDocument?.rootVisualElement?.Q<VisualElement>("img_CityMap")?.Focus();
        }

        private void SetWorkspaceVisible(bool visible)
        {
            VisualElement workspace = _hudDocument?.rootVisualElement?.Q<VisualElement>("WorkspaceRow");
            if (workspace != null)
                workspace.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private void ClearHighlight()
        {
            _highlightedPane?.RemoveFromClassList("tutorial-highlight");
            _highlightedPane = null;

            _pulseTask?.Pause();
            _pulseTask = null;
            if (_highlightedPane != null)
            {
                _highlightedPane.RemoveFromClassList("tutorial-highlight");
                _highlightedPane.RemoveFromClassList("tutorial-highlight--pulse");
                _highlightedPane = null;
            }
        }
    }
}
