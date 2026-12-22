using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using VampireService.Core;
using VampireService.Data.Enums;
using VampireService.Model;
using VampireService.Systems.Combat;
using VampireService.Systems.Dispatch;

namespace VampireService.DebugTools
{
    // Temporary IMGUI stand-in for the real UI so a full run can be played. Delete once the views cover the loop.
    public sealed class DebugHarness : MonoBehaviour
    {
        private const int MaxLogLines = 40;

        [SerializeField]
        private GameBootstrap bootstrap;

        private readonly List<string> log = new List<string>();
        private AgentState selectedAgent;
        private Vector2 scroll;

        // GameBootstrap runs first, so Events already exists here.
        private void OnEnable()
        {
            bootstrap.Events.DispatchResolved += OnDispatchResolved;
            bootstrap.Events.DayEnded += OnDayEnded;
            bootstrap.Events.RunEnded += OnRunEnded;
        }

        private void OnDisable()
        {
            if (bootstrap == null || bootstrap.Events == null)
            {
                return;
            }

            bootstrap.Events.DispatchResolved -= OnDispatchResolved;
            bootstrap.Events.DayEnded -= OnDayEnded;
            bootstrap.Events.RunEnded -= OnRunEnded;
        }

        private void OnGUI()
        {
            var flow = bootstrap != null ? bootstrap.Flow : null;
            if (flow == null)
            {
                return;
            }

            GUILayout.BeginArea(new Rect(10, 10, 560, Screen.height - 20));
            scroll = GUILayout.BeginScrollView(scroll);

            GUILayout.Label($"Phase: {flow.Phase.Value}");

            switch (flow.Phase.Value)
            {
                case GamePhase.NotStarted:
                    if (GUILayout.Button("Start run"))
                        StartRun(flow);
                    break;

                case GamePhase.DayIntro:
                    DrawRequests(flow.CurrentDay);
                    if (GUILayout.Button("Finish intro"))
                        flow.FinishIntro();
                    break;

                case GamePhase.Dispatching:
                    DrawDispatching(flow.CurrentDay, flow.Run);
                    break;

                case GamePhase.DayResult:
                    DrawOutcome(flow.LastOutcome, flow.Run);
                    if (GUILayout.Button("Continue"))
                        flow.ContinueFromResult();
                    break;

                case GamePhase.StatUpgrade:
                    DrawUpgrades(flow.Run);
                    if (GUILayout.Button("Done upgrading"))
                        flow.FinishStatUpgrade();
                    break;

                case GamePhase.Ending:
                    GUILayout.Label($"Ending: {flow.FinalEnding} ({flow.Run.TotalScore} correct)");
                    if (GUILayout.Button("New run"))
                        StartRun(flow);
                    break;
            }

            GUILayout.Space(12);
            GUILayout.Label("Log");
            foreach (string line in log)
            {
                GUILayout.Label(line);
            }

            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        private void DrawRequests(DayState day)
        {
            GUILayout.Label($"Day {day.DayNumber} requests:");

            foreach (var request in day.Requests)
            {
                string mark = request.IsMetBy(day.Collected) ? "[x]" : "[ ]";
                GUILayout.Label(
                    $"{mark} {request.RiddleNode}  (answer: {request.Target.DisplayName})"
                );
            }
        }

        private void StartRun(GameFlowController flow)
        {
            log.Clear();
            selectedAgent = null;
            flow.StartNewRun();
        }

        private void DrawDispatching(DayState day, RunState run)
        {
            DrawRequests(day);
            GUILayout.Label($"Failures: {day.Failures.Value}");

            GUILayout.Space(8);
            GUILayout.Label("Agents (pick one):");
            foreach (var agent in run.Agents)
            {
                string prefix = agent == selectedAgent ? "> " : "";
                GUI.enabled = agent.CanBeDispatched;
                if (GUILayout.Button($"{prefix}{agent}"))
                    selectedAgent = agent;
                GUI.enabled = true;
            }

            GUILayout.Space(8);
            GUILayout.Label("NPCs (click to send the selected agent):");
            foreach (var npc in day.Npcs.Where(n => n.IsAvailable))
            {
                string hint =
                    selectedAgent != null
                        ? $"  [{TypeChart.GetMatchup(selectedAgent.Specialty, npc.BloodType)}]"
                        : "";
                string label =
                    $"{npc.Name} ({npc.BloodType}, {npc.Archetype.TimeOfDay} {npc.Archetype.District}) {npc.Stats}{hint}";

                GUI.enabled =
                    selectedAgent != null
                    && bootstrap.Days.Check(selectedAgent, npc) == DispatchCheck.Ok;
                if (GUILayout.Button(label))
                    bootstrap.Days.Dispatch(selectedAgent, npc);
                GUI.enabled = true;
            }

            GUILayout.Space(8);
            if (GUILayout.Button("Report to the Overlord (end day)"))
                bootstrap.Days.Deliver();
        }

        private void DrawOutcome(DayOutcome outcome, RunState run)
        {
            GUILayout.Label(outcome.ToString());

            foreach (var (request, met) in outcome.Breakdown)
            {
                GUILayout.Label($"{(met ? "[x]" : "[ ]")} {request.Target.DisplayName}");
            }

            if (outcome.StatTokens > 0)
                GUILayout.Label($"+{outcome.StatTokens} stat tokens");
            if (outcome.Consequence != null)
                GUILayout.Label($"Consequence: {outcome.Consequence.Summary}");

            GUILayout.Label($"Run total: {run.TotalScore}");
        }

        private void DrawUpgrades(RunState run)
        {
            GUILayout.Label($"Tokens: {run.UnspentStatTokens.Value}");

            foreach (var agent in run.Agents)
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label($"{agent.Name} {agent.Stats.Value}");

                foreach (StatKind stat in System.Enum.GetValues(typeof(StatKind)))
                {
                    if (GUILayout.Button($"+{stat}"))
                        bootstrap.StatTokens.TrySpend(run, agent, stat);
                }

                GUILayout.EndHorizontal();
            }
        }

        // Same wording as the GDD's battle text examples.
        private void OnDispatchResolved(DispatchResult result)
        {
            var combat = result.Combat;
            string agentName = result.Agent.Name;
            string npcName = result.Npc.Name;

            foreach (var turn in combat.Turns)
            {
                string attacker = turn.Attacker == CombatSide.Agent ? agentName : npcName;
                string defender = turn.Attacker == CombatSide.Agent ? npcName : agentName;
                Add(
                    $"{attacker} attacked for {turn.Attack} damage! {defender} took {turn.Damage} damage!"
                );
            }

            if (combat.AgentWon)
                Add($"{npcName} was defeated! Collected 1 {result.Npc.BloodType} blood!");
            else if (combat.EndReason == CombatEndReason.Stalemate)
                Add($"Neither side could hurt the other. No blood was collected!");
            else
                Add($"{agentName} was defeated! No blood was collected!");

            Add($"{agentName}'s energy: {result.EnergyBefore} -> {result.EnergyAfter}");
            Add("");
        }

        private void OnDayEnded(DayOutcome outcome)
        {
            selectedAgent = null;
            Add($"--- {outcome} ---");
        }

        private void OnRunEnded(EndingType ending)
        {
            Add($"=== Ending: {ending} ===");
        }

        private void Add(string line)
        {
            log.Add(line);
            if (log.Count > MaxLogLines)
            {
                log.RemoveAt(0);
            }
        }
    }
}
