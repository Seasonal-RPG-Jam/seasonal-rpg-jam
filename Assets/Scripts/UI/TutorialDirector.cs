using UnityEngine;
using UnityEngine.UIElements;
using VampireService.Data;
using Yarn.Unity;

namespace VampireService.UI
{
    public class TutorialDirector : MonoBehaviour
    {
        [Header("References")]
        [SerializeField]
        private UIDocument _hudDocument;

        [SerializeField]
        private DialogueRunner _dialogueRunner;

        [SerializeField]
        private GameMapView _mapView;

        [SerializeField]
        private AgentDockView _agentDockView;

        [SerializeField]
        private RightInspectorController _inspector;

        [SerializeField]
        private NpcCardView _npcCardView;

        [SerializeField]
        private ShiftLoopController _shiftLoop;

        [Header("Tutorial Scripted Assets")]
        [SerializeField]
        private TargetDefinitionSO _dogWalkerTarget;

        [SerializeField]
        private AgentDefinitionSO _techieAgent;

        private VisualElement _highlightedPane;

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
        }

        private void OnDisable()
        {
            if (_dialogueRunner != null)
                _dialogueRunner.onDialogueComplete.RemoveListener(HandleTutorialComplete);
        }

        public void StartTutorial()
        {
            ClearHighlight();
            _mapView.SetLinearStage(0); // Tab 0 Onbording
            _dialogueRunner?.StartDialogue("Tutorial");
        }

        [YarnCommand("tut_highlight")]
        public void HighlightPane(string paneName)
        {
            ClearHighlight();
            VisualElement root = _hudDocument?.rootVisualElement;
            if (root == null)
                return;

            _highlightedPane = root.Q<VisualElement>(paneName);
            _highlightedPane?.AddToClassList("tutorial-highlight");
        }

        [YarnCommand("tut_show_map")]
        public void ShowMapTargets()
        {
            HighlightPane("MapLayer");
            _shiftLoop?.PrepareDayData(1);
            //_mapView?.SpawnTargetsForDay(1);
        }

        [YarnCommand("tut_inspect_dogwalker")]
        public void InspectDogWalker()
        {
            HighlightPane("InspectorPane");
            if (_dogWalkerTarget == null)
                return;

            _mapView?.SetRightPaneSelection(true);
            _npcCardView?.ShowNpc(
                _dogWalkerTarget.NpcId,
                _dogWalkerTarget.NpcName,
                _dogWalkerTarget.District,
                _dogWalkerTarget.Portrait,
                _dogWalkerTarget.ClueDescription,
                _dogWalkerTarget.Stats
            );
        }

        [YarnCommand("tut_show_agents")]
        public void ShowDayAgents()
        {
            HighlightPane("AgentsPane");
            _agentDockView?.SpawnAgentsForDay(1);
        }

        [YarnCommand("tut_resolve_dogwalker")]
        public void ResolveScriptedDogWalker()
        {
            ClearHighlight();
            if (_dogWalkerTarget == null)
                return;

            if (_techieAgent != null)
                _agentDockView?.SetSelectedAgent(_techieAgent.AgentId);

            // Marks Dog Walker drained, logs 1/3 correct blood, and flips riddle to Target 2
            _shiftLoop?.CompleteTutorialDispatch(_dogWalkerTarget.NpcId, _techieAgent?.AgentId);
        }

        private void HandleTutorialComplete()
        {
            ClearHighlight();
            // _mapView?.SetLinearStage(1); // Tab_Stage1: DAY 1
            _hudDocument?.rootVisualElement?.Q<VisualElement>("img_CityMap")?.Focus();
        }

        private void ClearHighlight()
        {
            _highlightedPane?.RemoveFromClassList("tutorial-highlight");
            _highlightedPane = null;
        }
    }
}
