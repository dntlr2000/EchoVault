namespace CodexRemix1.Game
{
    public enum MissionFailureReason
    {
        None = 0,
        DroneDestroyed = 1,
        EscapeTimeout = 2
    }

    public enum MissionPhase
    {
        Briefing = 0,
        ActivatingRelays = 1,
        VaultUnlocked = 2,
        CoreAcquired = 3,
        AlarmEscape = 4,
        FinalChoice = 5,
        Completed = 6
    }

    public enum MissionFinalChoice
    {
        None = 0,
        ReleaseNora = 1,
        DestroyCore = 2
    }
}
