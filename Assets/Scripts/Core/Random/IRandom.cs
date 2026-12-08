namespace VampireService.Core
{
    /// <summary>
    /// Source of randomness for game systems. Injected so tests can script
    /// exact results with ScriptedRandom.
    /// </summary>
    public interface IRandom
    {
        /// <summary>
        /// Returns an integer in [minInclusive, maxExclusive).
        /// Same convention as System.Random.Next(min, max).
        /// </summary>
        int Range(int minInclusive, int maxExclusive);
    }
}
