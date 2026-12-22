using System.Collections.Generic;
using System.Linq;
using VampireService.Core;
using VampireService.Data;
using VampireService.Data.Enums;

namespace VampireService.Model
{
    public sealed class DayState
    {
        public int DayNumber { get; }
        public DayScenario Scenario { get; }
        public IReadOnlyList<BloodRequest> Requests { get; }
        public IReadOnlyList<NpcInstance> Npcs { get; }
        public BloodInventory Collected { get; } = new BloodInventory();
        public ObservableValue<int> Wins { get; } = new ObservableValue<int>(0);
        public ObservableValue<int> Failures { get; } = new ObservableValue<int>(0);
        public bool IsOver { get; private set; }

        public DayState(
            int dayNumber,
            DayScenario scenario,
            IReadOnlyList<BloodRequest> requests,
            IReadOnlyList<NpcInstance> npcs
        )
        {
            DayNumber = dayNumber;
            Scenario = scenario;
            Requests = requests;
            Npcs = npcs;
        }

        public int RequestsMet => Requests.Count(r => r.IsMetBy(Collected));
        public bool AllRequestsMet => RequestsMet == Requests.Count;
        public IEnumerable<NpcInstance> AvailableNpcs => Npcs.Where(n => n.IsAvailable);

        public IEnumerable<NpcInstance> NpcsIn(District district, TimeOfDay time)
        {
            return Npcs.Where(n => n.Archetype.IsIn(district, time));
        }

        public void RecordWin(NpcInstance npc)
        {
            npc.MarkDrained();
            Collected.Add(npc.Archetype);
            Wins.Value++;
        }

        public void RecordLoss(NpcInstance npc)
        {
            npc.MarkRepelled();
            Failures.Value++;
        }

        public void Close()
        {
            IsOver = true;
        }
    }
}
