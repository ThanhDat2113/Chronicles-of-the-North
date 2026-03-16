/// <summary>
/// Static flag — thay thế EncounterCombatBridge trong Combat scene.
/// CombatManager đọc flag này trong StartEnemyPlan.
/// </summary>
public static class CombatStunFlag
{
    public static bool StunEnemies { get; set; }
    public static bool StunPlayers { get; set; }

    public static void Clear()
    {
        StunEnemies = false;
        StunPlayers = false;
    }
}