using System;
using System.Linq;
using UnityEngine;
using VampireService.Core;
using VampireService.Data.Enums;
using VampireService.Model;
using VampireService.Systems.Combat;
using VampireService.Systems.Dispatch;
using VampireService.UI;

namespace VampireService.Presentation
{
    // Shows an NPC when its pin is clicked, previews the matchup with the selected agent,
    // and sends the agent out on Dispatch.
    public sealed class NpcCardPresenter : MonoBehaviour
    {
        [SerializeField]
        private GameBootstrap bootstrap;

        [SerializeField]
        private GameMapView mapView;

        [SerializeField]
        private NpcCardView cardView;

        [SerializeField]
        private AgentDockPresenter agents;

        [Tooltip("Optional. Resets the right pane when a new day starts.")]
        [SerializeField]
        private RightInspectorController inspector;

        private NpcInstance shownNpc;

        private void OnEnable()
        {
            bootstrap.Events.DayStarted += HandleDayStarted;
            bootstrap.Events.DispatchResolved += HandleDispatchResolved;
            mapView.OnMapPinClicked += ShowNpc;
            cardView.OnDispatchClicked += HandleDispatchClicked;
            cardView.OnCloseClicked += HandleClosed;
            agents.SelectionChanged += RefreshAssignment;
        }

        private void OnDisable()
        {
            bootstrap.Events.DayStarted -= HandleDayStarted;
            bootstrap.Events.DispatchResolved -= HandleDispatchResolved;
            mapView.OnMapPinClicked -= ShowNpc;
            cardView.OnDispatchClicked -= HandleDispatchClicked;
            cardView.OnCloseClicked -= HandleClosed;
            agents.SelectionChanged -= RefreshAssignment;
        }

        private void ShowNpc(string pinId)
        {
            var npc = bootstrap.Flow.CurrentDay?.Npcs.FirstOrDefault(n =>
                MapPresenter.PinId(n) == pinId
            );
            if (npc == null)
            {
                return;
            }

            shownNpc = npc;
            var archetype = npc.Archetype;

            cardView.ShowNpc(
                pinId,
                npc.Name,
                archetype.District,
                archetype.Icon,
                archetype.Description,
                npc.Stats
            );
            mapView?.SetSelectedPin(pinId);
            mapView.SetRightPaneSelection(true);
            RefreshAssignment(agents.SelectedAgent);
        }

        private void RefreshAssignment(AgentState agent)
        {
            if (shownNpc == null)
            {
                return;
            }

            if (agent == null || bootstrap.Days.Check(agent, shownNpc) != DispatchCheck.Ok)
            {
                cardView.ClearAssignedAgent();
                return;
            }

            cardView.SetAssignedAgent(
                agent.Name,
                TypeChart.GetMatchup(agent.Specialty, shownNpc.BloodType),
                agent.Definition.Portrait
            );
        }

        private void HandleDispatchClicked(string npcId)
        {
            var agent = agents.SelectedAgent;

            if (
                bootstrap.Flow.Phase.Value != GamePhase.Dispatching
                || agent == null
                || shownNpc == null
            )
                return;
            if (MapPresenter.PinId(shownNpc) != npcId)
                return;

            if (bootstrap.Days.Check(agent, shownNpc) != DispatchCheck.Ok)
            {
                RefreshAssignment(agent);
                return;
            }

            bootstrap.Days.Dispatch(agent, shownNpc);
        }

        // The card stays open after a fight so the player can see who they just met.
        // Dispatch greys out because the NPC is gone for the day.
        private void HandleDispatchResolved(DispatchResult result)
        {
            if (result.Npc == shownNpc)
            {
                mapView?.SetSelectedPin(null);
                RefreshAssignment(agents.SelectedAgent);
            }

            RefreshDistrictCounts();
        }

        private void HandleClosed()
        {
            shownNpc = null;
            mapView?.SetSelectedPin(null);

            if (inspector != null)
                inspector.ShowDistrictOverview();
        }

        private void RefreshDistrictCounts()
        {
            var day = bootstrap.Flow.CurrentDay;
            if (inspector == null || day == null)
                return;

            foreach (District district in Enum.GetValues(typeof(District)))
            {
                int count = day.AvailableNpcs.Count(n => n.Archetype.District == district);
                inspector.SetDistrictSummary(district, $"Targets active: {count}");
            }
        }

        private void HandleDayStarted(DayState day)
        {
            shownNpc = null;
            cardView.Hide();
            mapView?.SetSelectedPin(null);

            if (inspector != null)
            {
                inspector.ShowDistrictOverview();
            }

            RefreshDistrictCounts();
        }
    }
}
