namespace VampireService.Model
{
    public enum DayEndReason
    {
        Delivered = 0,
        AllRequestsMet = 1,
        TooManyFailures = 2,
        NoAgentsLeft = 3,
        NoNpcsLeft = 4,
    }
}
