public enum EncounterOutcome
{
    ParryPerfect,  // Bấm trong vùng Perfect → enemy stun lượt 1
    ParrySuccess,  // Bấm trong vùng Hit    → không có effect
    ParryFail,     // Miss hoặc bấm sai     → player stun lượt 1
}

public class EncounterResult
{
    public EncounterOutcome Outcome;
}