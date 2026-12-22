using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace VampireService.Presentation
{
    // Builds its own elements so it works without a UXML. Every element has a battle-* class,
    // so it can be restyled in USS or swapped for a template once the layout is designed.
    public sealed class BattleView : MonoBehaviour
    {
        private const int VisibleLines = 4;

        [SerializeField]
        private UIDocument hudDocument;

        public event Action ContinueClicked;

        private readonly List<string> lines = new List<string>();

        private VisualElement overlay;
        private Label agentNameLabel;
        private Label agentStatsLabel;
        private Label npcNameLabel;
        private Label npcStatsLabel;
        private Label messageLabel;
        private Button continueButton;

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

            Build(root);
            Hide();
        }

        private void OnDisable()
        {
            if (continueButton != null)
                continueButton.clicked -= HandleContinue;

            overlay?.RemoveFromHierarchy();
            overlay = null;
        }

        public void Show(string agentName, string npcName)
        {
            lines.Clear();
            messageLabel.text = "";
            agentNameLabel.text = agentName;
            npcNameLabel.text = npcName;

            overlay.style.display = DisplayStyle.Flex;
            overlay.BringToFront();
            continueButton.Focus();
        }

        public void Hide()
        {
            if (overlay != null)
                overlay.style.display = DisplayStyle.None;
        }

        public void SetAgentStats(int hp, int maxHp, int attack, int defense)
        {
            agentStatsLabel.text = StatsText(hp, maxHp, attack, defense);
        }

        public void SetNpcStats(int hp, int maxHp, int attack, int defense)
        {
            npcStatsLabel.text = StatsText(hp, maxHp, attack, defense);
        }

        // Supports rich text, e.g. <color=#E06666>Name</color>.
        public void AddLine(string text)
        {
            lines.Add(text);
            if (lines.Count > VisibleLines)
                lines.RemoveAt(0);

            messageLabel.text = string.Join("\n", lines);
        }

        public void SetContinueText(string text)
        {
            continueButton.text = text;
        }

        private static string StatsText(int hp, int maxHp, int attack, int defense)
        {
            return $"HP {hp}/{maxHp}   At. {attack}   Def. {defense}";
        }

        private void HandleContinue()
        {
            ContinueClicked?.Invoke();
        }

        private void Build(VisualElement root)
        {
            overlay = new VisualElement { name = "BattleOverlay" };
            overlay.AddToClassList("battle-overlay");
            overlay.style.position = Position.Absolute;
            overlay.style.left = 0;
            overlay.style.top = 0;
            overlay.style.right = 0;
            overlay.style.bottom = 0;
            overlay.style.alignItems = Align.Center;
            overlay.style.justifyContent = Justify.Center;
            overlay.style.backgroundColor = new Color(0.05f, 0.1f, 0.08f, 0.92f);

            var title = new Label("Battle!");
            title.AddToClassList("battle-title");
            title.style.fontSize = 28;
            title.style.color = Color.white;
            overlay.Add(title);

            var cards = new VisualElement();
            cards.AddToClassList("battle-cards");
            cards.style.flexDirection = FlexDirection.Row;
            cards.style.marginTop = 16;
            cards.style.marginBottom = 16;
            overlay.Add(cards);

            // Agent on the left, NPC on the right, as in the GDD mockup.
            cards.Add(BuildCard("battle-card--agent", new Color(0.75f, 0.83f, 0.98f), out agentNameLabel, out agentStatsLabel));
            cards.Add(BuildCard("battle-card--npc", new Color(0.98f, 0.78f, 0.78f), out npcNameLabel, out npcStatsLabel));

            messageLabel = new Label();
            messageLabel.AddToClassList("battle-message");
            messageLabel.style.color = Color.white;
            messageLabel.style.fontSize = 18;
            messageLabel.style.unityTextAlign = TextAnchor.MiddleCenter;
            messageLabel.style.minHeight = 110;
            overlay.Add(messageLabel);

            continueButton = new Button { text = "SKIP" };
            continueButton.AddToClassList("battle-continue");
            continueButton.style.marginTop = 12;
            continueButton.clicked += HandleContinue;
            overlay.Add(continueButton);

            root.Add(overlay);
        }

        private static VisualElement BuildCard(string modifierClass, Color background, out Label nameLabel, out Label statsLabel)
        {
            var card = new VisualElement();
            card.AddToClassList("battle-card");
            card.AddToClassList(modifierClass);
            card.style.width = 220;
            card.style.marginLeft = 24;
            card.style.marginRight = 24;
            card.style.paddingTop = 12;
            card.style.paddingBottom = 12;
            card.style.alignItems = Align.Center;
            card.style.backgroundColor = background;

            nameLabel = new Label();
            nameLabel.AddToClassList("battle-card-name");
            nameLabel.style.fontSize = 20;
            nameLabel.style.color = Color.black;

            statsLabel = new Label();
            statsLabel.AddToClassList("battle-card-stats");
            statsLabel.style.color = Color.black;

            card.Add(nameLabel);
            card.Add(statsLabel);
            return card;
        }
    }
}
