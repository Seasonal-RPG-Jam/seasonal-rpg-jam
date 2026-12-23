using System;
using System.Linq;
using UnityEngine;
using VampireService.Core;
using VampireService.Data.Enums;
using VampireService.Model;
using VampireService.UI;

namespace VampireService.Presentation
{
    // Agent cards, which agent is selected for dispatch, and spending stat tokens.
    // Turn off AgentDockView's "Spawn Agents On Start" and "Spawn Temp Agents When Empty".
    public sealed class AgentDockPresenter : MonoBehaviour
    {
        [SerializeField]
        private GameBootstrap bootstrap;

        [SerializeField]
        private AgentDockView dockView;

        [SerializeField] 
        private RightInspectorController inspector;

        private readonly DisposableBag runBindings = new DisposableBag();
        private IDisposable phaseBinding;

        public AgentState SelectedAgent { get; private set; }
        public event Action<AgentState> SelectionChanged;

        public static string AgentId(AgentState agent) => agent.Specialty.ToString();

        private GamePhase Phase => bootstrap.Flow.Phase.Value;

        private void OnEnable()
        {
            bootstrap.Events.DayStarted += Rebuild;
            dockView.OnAgentCardClicked += HandleCardClicked;
            dockView.OnStatUpgradeClicked += HandleUpgradeClicked;
            phaseBinding = bootstrap.Flow.Phase.Subscribe(HandlePhaseChanged, invokeNow: false);
        }

        private void OnDisable()
        {
            bootstrap.Events.DayStarted -= Rebuild;
            dockView.OnAgentCardClicked -= HandleCardClicked;
            dockView.OnStatUpgradeClicked -= HandleUpgradeClicked;
            phaseBinding?.Dispose();
            runBindings.Clear();
        }

        private void Rebuild(DayState day)
        {
            var run = bootstrap.Flow.Run;

            runBindings.Clear();
            dockView.ClearRoster();
            Select(null);

            foreach (var agent in run.Agents)
            {
                string id = AgentId(agent);
                dockView.AddAgentCard(id, agent.Name, agent.Definition.Portrait, false, agent.Stats.Value);

                runBindings.Add(agent.Stats.Subscribe(stats => dockView.UpdateAgentStats(id, stats)));
                runBindings.Add(agent.Energy.Subscribe(_ => RefreshStatus(agent)));
                runBindings.Add(agent.CurrentHp.Subscribe(_ => RefreshStatus(agent)));
            }

            runBindings.Add(run.UnspentStatTokens.Subscribe(_ => RefreshAll(), invokeNow: false));
        }

        private void RefreshAll()
        {
            var run = bootstrap.Flow.Run;
            if (run == null)
            {
                return;
            }

            foreach (var agent in run.Agents)
            {
                RefreshStatus(agent);
            }
        }

        private void RefreshStatus(AgentState agent)
        {
            string text;
            bool available;

            if (Phase == GamePhase.StatUpgrade)
            {
                text = $"{bootstrap.Flow.Run.UnspentStatTokens.Value} TOKENS LEFT";
                available = true; // the upgrade buttons sit inside the card, so it has to stay enabled
            }
            else if (agent.IsDowned)
            {
                text = "DOWNED";
                available = false;
            }
            else if (agent.Energy.Value <= 0)
            {
                text = "RESTING";
                available = false;
            }
            else
            {
                text = $"READY ({agent.Energy.Value}/{agent.Definition.BaseEnergy})";
                available = true;
            }

            dockView.UpdateAgentStatus(AgentId(agent), text, available);

            if (agent == SelectedAgent && !agent.CanBeDispatched)
            {
                Select(null);
            }
        }

        private void HandlePhaseChanged(GamePhase phase)
        {
            dockView.SetUpgradeButtonsVisible(phase == GamePhase.StatUpgrade);
            RefreshAll();

            if (phase != GamePhase.Dispatching)
            {
                Select(null);
            }
        }

        private void HandleCardClicked(string agentId)
        {
            var agent = FindAgent(agentId);

            if (Phase == GamePhase.Dispatching && agent != null && agent.CanBeDispatched)
            {
                Select(agent);
                if (inspector != null && !inspector.IsShowingNpcCard)
                    inspector.ShowAgentBio(agent);
            }
            else
            {
                // The view highlights the card on click, so put the highlight back.
                dockView.SetSelectedAgent(SelectedAgent != null ? AgentId(SelectedAgent) : null);
            }
        }

        private void HandleUpgradeClicked(string agentId, AgentDockView.StatKind viewStat)
        {
            var agent = FindAgent(agentId);
            if (Phase != GamePhase.StatUpgrade || agent == null)
            {
                return;
            }

            // The view has its own StatKind with the same order as ours. Goes away in the data merge.
            var stat = (StatKind)(int)viewStat;
            var run = bootstrap.Flow.Run;
            bootstrap.StatTokens.TrySpend(run, agent, stat);

            // There's no "done" button in the views yet, so the upgrade screen ends when the tokens run out.
            if (run.UnspentStatTokens.Value <= 0)
            {
                bootstrap.Flow.FinishStatUpgrade();
            }
        }

        private AgentState FindAgent(string agentId)
        {
            return bootstrap.Flow.Run?.Agents.FirstOrDefault(a => AgentId(a) == agentId);
        }

        private void Select(AgentState agent)
        {
            SelectedAgent = agent;
            dockView.SetSelectedAgent(agent != null ? AgentId(agent) : null);
            SelectionChanged?.Invoke(agent);
        }
    }
}
