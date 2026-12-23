using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using FMODUnity;

namespace VampireService.Presentation
{
    public sealed class BattleView : MonoBehaviour
    {
        private const int VisibleLines = 4;

        [SerializeField]
        private UIDocument hudDocument;

        [Header("FMOD Audio")]
        [SerializeField] private EventReference _hoverSound;
        [SerializeField] private EventReference _clickSound;

        public event Action ContinueClicked;

        private readonly List<string> lines = new List<string>();

        private VisualElement modalInstance;
        private VisualElement overlay;
        private VisualElement agentPortraitEl;
        private VisualElement npcPortraitEl;
        private Label agentNameLabel;
        private Label agentStatsLabel;
        private Label npcNameLabel;
        private Label npcStatsLabel;
        private Label messageLabel;
        private Button continueButton;
        private Label titleLabel;

        private void Awake()
        {
            if (hudDocument == null)
                hudDocument = GetComponent<UIDocument>();
        }

        private void OnEnable()
        {
            var root = hudDocument.rootVisualElement;
            if (root == null)
                return;

            modalInstance = root.Q<VisualElement>("BattleModalInstance");
            overlay = root.Q<VisualElement>("BattleOverlay");
            agentPortraitEl = root.Q<VisualElement>("Img_BattleAgentPortrait");
            npcPortraitEl = root.Q<VisualElement>("Img_BattleNpcPortrait");
            agentNameLabel = root.Q<Label>("Lbl_BattleAgentName");
            agentStatsLabel = root.Q<Label>("Lbl_BattleAgentStats");
            npcNameLabel = root.Q<Label>("Lbl_BattleNpcName");
            npcStatsLabel = root.Q<Label>("Lbl_BattleNpcStats");
            messageLabel = root.Q<Label>("Lbl_BattleMessage");
            continueButton = root.Q<Button>("Btn_BattleContinue");
            titleLabel = root.Q<Label>("Lbl_BattleTitle");

            if (continueButton != null)
            {
                continueButton.focusable = true;
                continueButton.RegisterCallback<PointerEnterEvent>(HandleButtonHover);
                continueButton.RegisterCallback<FocusInEvent>(HandleButtonFocus);
                continueButton.RegisterCallback<ClickEvent>(HandleContinueClick);
            }

            Hide();
        }

        private void OnDisable()
        {
            if (continueButton != null)
            {
                continueButton.UnregisterCallback<PointerEnterEvent>(HandleButtonHover);
                continueButton.UnregisterCallback<FocusInEvent>(HandleButtonFocus);
                continueButton.UnregisterCallback<ClickEvent>(HandleContinueClick);
            }
        }

        public void Show(string agentName, string npcName, Sprite agentPortrait = null, Sprite npcPortrait = null)
        {
            lines.Clear();
            if (messageLabel != null) messageLabel.text = "";
            if (agentNameLabel != null) agentNameLabel.text = agentName.ToUpper();
            if (npcNameLabel != null) npcNameLabel.text = npcName.ToUpper();

            ApplyPortrait(agentPortraitEl, agentPortrait);
            ApplyPortrait(npcPortraitEl, npcPortrait);

            if (modalInstance != null)
            {
                modalInstance.style.display = DisplayStyle.Flex;
                modalInstance.BringToFront();
            }

            if (overlay != null)
            {
                overlay.style.display = DisplayStyle.Flex;
                overlay.BringToFront();
            }

            continueButton?.Focus();
        }

        public void Hide()
        {
            if (overlay != null)
                overlay.style.display = DisplayStyle.None;
            if (modalInstance != null)
                modalInstance.style.display = DisplayStyle.None;
        }

        public void SetAgentStats(int hp, int maxHp, int attack, int defense)
        {
            if (agentStatsLabel != null)
                agentStatsLabel.text = StatsText(hp, maxHp, attack, defense);
        }

        public void SetNpcStats(int hp, int maxHp, int attack, int defense)
        {
            if (npcStatsLabel != null)
                npcStatsLabel.text = StatsText(hp, maxHp, attack, defense);
        }

        public void AddLine(string text)
        {
            lines.Add(text);
            if (lines.Count > VisibleLines)
                lines.RemoveAt(0);

            if (messageLabel != null)
                messageLabel.text = string.Join("\n", lines);
        }

        public void SetContinueText(string text)
        {
            if (continueButton != null)
                continueButton.text = text;
        }

        private static void ApplyPortrait(VisualElement el, Sprite sprite)
        {
            if (el == null) return;
            el.style.backgroundImage = sprite != null ? new StyleBackground(sprite) : StyleKeyword.None;
            el.style.display = sprite != null ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private static string StatsText(int hp, int maxHp, int attack, int defense)
        {
            return $"HP {hp}/{maxHp}  |  ATK {attack}  |  DEF {defense}";
        }

        private void HandleButtonHover(PointerEnterEvent evt)
        {
            if (!_hoverSound.IsNull)
                RuntimeManager.PlayOneShot(_hoverSound);
        }

        private void HandleButtonFocus(FocusInEvent evt)
        {
            if (!_hoverSound.IsNull)
                RuntimeManager.PlayOneShot(_hoverSound);
        }

        private void HandleContinueClick(ClickEvent evt)
        {
            if (!_clickSound.IsNull)
                RuntimeManager.PlayOneShot(_clickSound);

            ContinueClicked?.Invoke();
        }

        public void SetOutcome(bool agentWon)
        {
            if (titleLabel == null) return;

            titleLabel.text = agentWon
                ? "VICTORY — BLOOD COLLECTED"
                : "REPELLED — NO BLOOD";

            titleLabel.style.color = agentWon
                ? new Color(0.43f, 0.88f, 0.58f, 1f)
                : new Color(0.95f, 0.35f, 0.42f, 1f);
        }
    }
}
