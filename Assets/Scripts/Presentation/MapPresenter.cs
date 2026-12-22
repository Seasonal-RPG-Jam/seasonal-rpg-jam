using System;
using System.Collections.Generic;
using UnityEngine;
using VampireService.Core;
using VampireService.Data.Enums;
using VampireService.Model;
using VampireService.UI;

namespace VampireService.Presentation
{
    // Pins, the blood cooler and the day counter. Turn off GameMapView's "Spawn Targets On Start",
    // otherwise its Start clears these pins.
    public sealed class MapPresenter : MonoBehaviour
    {
        [SerializeField]
        private GameBootstrap bootstrap;

        [SerializeField]
        private GameMapView mapView;

        private readonly DisposableBag dayBindings = new DisposableBag();

        public static string PinId(NpcInstance npc) => npc.Id.ToString();

        private void OnEnable()
        {
            bootstrap.Events.DayStarted += ShowDay;
            bootstrap.Events.DayEnded += ShowEvaluation;
            mapView.OnDeliverBloodClicked += HandleDeliver;
        }

        private void OnDisable()
        {
            bootstrap.Events.DayStarted -= ShowDay;
            bootstrap.Events.DayEnded -= ShowEvaluation;
            mapView.OnDeliverBloodClicked -= HandleDeliver;
            dayBindings.Clear();
        }

        private void ShowEvaluation(DayOutcome outcome)
        {
            mapView.SetLinearStage(outcome.DayNumber * 2);
        }

        private void ShowDay(DayState day)
        {
            dayBindings.Clear();
            mapView.ClearAllPins();
            mapView.SetDayDisplay(day.DayNumber, bootstrap.Config.NumberOfDays);
            mapView.SetLinearStage(day.DayNumber * 2 - 1);

            foreach (var npc in day.Npcs)
            {
                string id = PinId(npc);
                var archetype = npc.Archetype;

                mapView.SpawnMapPin(
                    id,
                    archetype.MapPosition,
                    npc.Name,
                    archetype.District,
                    archetype.Icon
                );
                dayBindings.Add(npc.Status.Subscribe(status => mapView.SetPinStatus(id, status)));
            }

            dayBindings.Add(
                day.Collected.Vials.Subscribe(
                    (_, _) => RefreshCooler(day),
                    (_, _) => RefreshCooler(day),
                    () => RefreshCooler(day)
                )
            );
        }

        private void RefreshCooler(DayState day)
        {
            var counts = new Dictionary<BloodType, int>();

            foreach (BloodType type in Enum.GetValues(typeof(BloodType)))
            {
                counts[type] = day.Collected.CountOf(type);
            }

            mapView.UpdateBloodCooler(counts);
        }

        private void HandleDeliver()
        {
            var flow = bootstrap.Flow;

            // The button is always on screen, and the day can end on its own before it's pressed.
            if (flow.Phase.Value != GamePhase.Dispatching || flow.CurrentDay.IsOver)
            {
                return;
            }

            bootstrap.Days.Deliver();
        }
    }
}
