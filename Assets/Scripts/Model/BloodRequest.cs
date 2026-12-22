using VampireService.Data;

namespace VampireService.Model
{
    // One line of the Overlord's grocery list. Riddles point at a specific NPC, not just a blood type.
    public sealed class BloodRequest
    {
        public NpcArchetypeDefinition Target { get; }
        public int Amount { get; }
        // The riddle text itself lives in Yarn.
        public string RiddleNode { get; }

        public BloodRequest(NpcArchetypeDefinition target, int amount, string riddleNode)
        {
            Target = target;
            Amount = amount;
            RiddleNode = riddleNode;
        }

        public bool IsMetBy(BloodInventory inventory)
        {
            return inventory.CountOf(Target) >= Amount;
        }
    }
}
