namespace VampireService.Core
{
    // The main menu is its own scene, so the flow starts at a run.
    public enum GamePhase
    {
        NotStarted = 0,
        DayIntro = 1,
        Dispatching = 2,
        DayResult = 3,
        StatUpgrade = 4,
        Ending = 5,
    }
}
