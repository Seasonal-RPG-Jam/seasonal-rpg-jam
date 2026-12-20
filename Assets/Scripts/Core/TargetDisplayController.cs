using System.Collections.Generic;
using UnityEngine;
using VampireService.Data;
using VampireService.Data.Enums;
using VampireService.UI;

namespace VampireService.Core
{
    public class TargetDisplayController : MonoBehaviour
    {
        [Header("UI Views")]
        [SerializeField] private GameMapView _mapView;
        [SerializeField] private NpcCardView _npcCardView;

        [Header("Targets")]
        [SerializeField] private int _startingDay = 1;
        [SerializeField] private int _totalDays = 3;
        [SerializeField] private List<TargetDefinitionSO> _allTargets = new List<TargetDefinitionSO>();

        private readonly Dictionary<string, TargetDefinitionSO> _targetsById = 
            new Dictionary<string, TargetDefinitionSO>();

        private void OnEnable() 
        {
            if (_mapView != null)
                _mapView.OnMapPinClicked += HandlePinClicked;
        }

        private void OnDisable() 
        {
            if (_mapView != null)
                _mapView.OnMapPinClicked -= HandlePinClicked;
        }

        private void Start() 
        {
            LoadDay(_startingDay);
        }


        public void LoadDay(int dayNumber)
        {
            if (_mapView == null) return;

            _mapView.ClearAllPins();
            _mapView.SetDayDisplay(dayNumber, _totalDays);
            _targetsById.Clear();

            foreach (TargetDefinitionSO target in _allTargets)
            {
                if (target == null || target.DayAvailable != dayNumber) continue;
                if (string.IsNullOrEmpty(target.NpcId)) continue;

                _targetsById[target.NpcId] = target;
                _mapView.SpawnMapPin(
                    target.NpcId,
                    target.NormalizedMapPosition,
                    target.NpcName,
                    target.District,
                    target.GetPinSprite()
                );

                _mapView.SetPinStatus(target.NpcId, NpcStatus.Available);
            }
        }


        private void HandlePinClicked(string pinId)
        {
            if (_npcCardView == null) return;
            if(!_targetsById.TryGetValue(pinId, out TargetDefinitionSO target)) return;

            _npcCardView.ShowNpc(
                target.NpcId,
                target.NpcName,
                target.District,
                target.Portrait,
                target.ClueDescription,
                target.Stats
            );
        }

    }
}
