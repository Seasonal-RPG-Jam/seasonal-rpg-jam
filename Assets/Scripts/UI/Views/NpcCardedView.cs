using System;
using UnityEngine;
using UnityEngine.UIElements;
using FMODUnity;
using VampireService.Core;
using VampireService.Data;
using VampireService.Data.Enums;

namespace VampireService.UI
{
    public class NpcCardView : MonoBehaviour
    {
        [Header("UI Document")]
        [SerializeField] private UIDocument _hudDocument;

        [Header("FMOD Audio")]
        [SerializeField] private EventReference _hoverSound;
        [SerializeField] private EventReference _dispatchSound;
        [SerializeField] private EventReference _closeSound;

        // Programmer Hooks (Outputs)
        public event Action<string> OnDispatchClicked;
        public event Action OnCloseClicked;

        private readonly DisposableBag _bindings = new DisposableBag();

        private VisualElement _cardRoot;
        private VisualElement _portrait;
        private Label _nameLabel;
        private Label _districtLabel;
        private Label _clueLabel;
        private Label _statsLabel;
        private Label _assignedAgentLabel;
        private Label _matchupLabel;
        private Button _dispatchButton;
        private Button _closeButton;

        private string _currentNpcId;

        private VisualElement _assignedAgentPortrait;


        private void Awake()
        {
            if (_hudDocument == null)
                _hudDocument = GetComponent<UIDocument>();
        }

        private void OnEnable()
        {
            var root = _hudDocument.rootVisualElement;
            if (root == null) return;

            _cardRoot = root.Q<VisualElement>("NpcCardPanel");
            _portrait = root.Q<VisualElement>("Img_NpcPortrait");
            _nameLabel = root.Q<Label>("Lbl_NpcName");
            _districtLabel = root.Q<Label>("Lbl_NpcDistrict");
            _clueLabel = root.Q<Label>("Lbl_NpcClue");
            _statsLabel = root.Q<Label>("Lbl_NpcStats");
            _assignedAgentLabel = root.Q<Label>("Lbl_AssignedAgent");
            _matchupLabel = root.Q<Label>("Lbl_MatchupPreview");
            _dispatchButton = root.Q<Button>("Btn_Dispatch");
            _closeButton = root.Q<Button>("Btn_CloseNpcCard");
            _assignedAgentPortrait = root.Q<VisualElement>("Img_AssignedAgentPortrait");


            if (_dispatchButton != null)
            {
                _dispatchButton.RegisterCallback<ClickEvent>(HandleDispatchClicked);
                _dispatchButton.RegisterCallback<PointerEnterEvent>(HandleHover);
            }

            if (_closeButton != null)
            {
                _closeButton.RegisterCallback<ClickEvent>(HandleCloseClicked);
                _closeButton.RegisterCallback<PointerEnterEvent>(HandleHover);
            }

            Hide();
        }

        private void OnDisable()
        {
            if (_dispatchButton != null)
            {
                _dispatchButton.UnregisterCallback<ClickEvent>(HandleDispatchClicked);
                _dispatchButton.UnregisterCallback<PointerEnterEvent>(HandleHover);
            }

            if (_closeButton != null)
            {
                _closeButton.UnregisterCallback<ClickEvent>(HandleCloseClicked);
                _closeButton.UnregisterCallback<PointerEnterEvent>(HandleHover);
            }
        }

        private void OnDestroy() => _bindings.Dispose();

        private void HandleHover(PointerEnterEvent evt) => RuntimeManager.PlayOneShot(_hoverSound);

        private void HandleDispatchClicked(ClickEvent evt)
        {
            if (_dispatchButton != null)
                {
                    _dispatchButton.SetEnabled(false);
                    _dispatchButton.text = "DISPATCHED";
                }
                
            RuntimeManager.PlayOneShot(_dispatchSound);
            OnDispatchClicked?.Invoke(_currentNpcId);
        }

        private void HandleCloseClicked(ClickEvent evt)
        {
            RuntimeManager.PlayOneShot(_closeSound);
            Hide();
            OnCloseClicked?.Invoke();
        }


        public void ShowNpc(string npcId, string npcName, District district, Sprite portrait, string clueDescription, CombatStats stats)
        {
            _currentNpcId = npcId;

            if (_nameLabel != null) _nameLabel.text = npcName;
            if (_districtLabel != null) _districtLabel.text = district.ToString().ToUpper();
            if (_clueLabel != null) _clueLabel.text = clueDescription;
            if (_statsLabel != null)
                _statsLabel.text = $"HP: {stats.Get(StatKind.MaxHp)}  |  ATK: {stats.Get(StatKind.Attack)}  |  DEF: {stats.Get(StatKind.Defense)}";

            if (_portrait != null)
            {
                _portrait.style.backgroundImage = portrait != null
                    ? new StyleBackground(portrait)
                    : StyleKeyword.None;
            }

            ClearAssignedAgent();

            if (_dispatchButton != null) _dispatchButton.text = "DISPATCH";

            if (_cardRoot != null)
                _cardRoot.style.display = DisplayStyle.Flex;
        }

        public void SetAssignedAgent(string agentName, Matchup matchup, Sprite agentPortrait = null)
        {
            if (_assignedAgentPortrait != null)
            {
                _assignedAgentPortrait.style.backgroundImage = agentPortrait != null
                    ? new StyleBackground(agentPortrait)
                    : StyleKeyword.None;
                _assignedAgentPortrait.style.display = agentPortrait != null
                    ? DisplayStyle.Flex
                    : DisplayStyle.None;
            }

            if (_assignedAgentLabel != null)
                _assignedAgentLabel.text = $"Assigned: {agentName}";

            if (_matchupLabel != null)
            {
                _matchupLabel.text = $"Matchup: {matchup}";
                _matchupLabel.style.color = matchup switch
                {
                    Matchup.Advantage => new StyleColor(new Color(0.43f, 0.84f, 0.55f)),
                    Matchup.Disadvantage => new StyleColor(new Color(0.90f, 0.40f, 0.40f)),
                    _ => new StyleColor(new Color(0.90f, 0.85f, 0.65f))
                };
            }

            _dispatchButton?.SetEnabled(true);
        }

        public void ClearAssignedAgent()
        {
            if (_assignedAgentPortrait != null)
            {
                _assignedAgentPortrait.style.backgroundImage = StyleKeyword.None;
                _assignedAgentPortrait.style.display = DisplayStyle.None;
            }

            if (_assignedAgentLabel != null)
                _assignedAgentLabel.text = "Select an Agent from the dock...";

            if (_matchupLabel != null)
                _matchupLabel.text = "";

            _dispatchButton?.SetEnabled(false);
        }


        public void Hide()
        {
            if (_cardRoot != null)
                _cardRoot.style.display = DisplayStyle.None;
        }

        public void Unbind() => _bindings.Clear();

        [ContextMenu("Test Show NPC Card")]
        private void TestShowNpc()
        {
            ShowNpc("npc_1", "DJ Velvet", District.Entertainment, null,
                "Surrounded by adoring fans and flashing neon lights. Smells strongly of expensive cologne.",
                new CombatStats(14, 5, 4));
            SetAssignedAgent("Carmilla", Matchup.Advantage);
        }
    }
}
