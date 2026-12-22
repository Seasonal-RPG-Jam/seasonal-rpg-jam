using UnityEngine;
using VampireService.Data;
using VampireService.Data.Enums;

namespace VampireService.Data
{
    [CreateAssetMenu(fileName = "NewTarget", menuName = "Vampire Service/Target Definition")]
    public class TargetDefinitionSO : ScriptableObject
    {
        [Header("Identity")]
        public string NpcId;
        public string NpcName;
        public District District;
        public BloodType BloodType;

        [Header("Visuals")]
        public Sprite Portrait;

        [Tooltip("Optional smaller icon for the map pin. Falls back to Portrait if left empty.")]
        public Sprite PinIcon;

        [Header("Map Placement (0 to 1)")]
        public Vector2 NormalizedMapPosition = new Vector2(0.5f, 0.5f);
        public int DayAvailable = 1;

        [Header("Encounter Details")]
        [TextArea(2, 4)]
        public string ClueDescription;
        public CombatStats Stats = new CombatStats(10, 4, 3);

        public Sprite GetPinSprite() => PinIcon != null ? PinIcon : Portrait;
    }
}
