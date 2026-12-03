using UnityEngine.SceneManagement;

// Enabled only by the Editor trial runner while CombatBalanceTest is playing.
// All other scenes retain the existing gameplay values.
public static class CombatBalanceTrialSettings
{
    public static bool Proposed { get; set; }
    public static bool Intermediate { get; set; }

    private static bool IsProposed => Proposed &&
        SceneManager.GetActiveScene().name == "CombatBalanceTest";
    private static bool IsIntermediate => Intermediate &&
        SceneManager.GetActiveScene().name == "CombatBalanceTest";

    public static float HealthPerStatLevel => IsIntermediate ? .075f : IsProposed ? .05f : GameplayProgressionRules.HealthPerStatLevel;
    public static float MovementPerStatLevel => IsIntermediate ? .0175f : IsProposed ? .01f : GameplayProgressionRules.MovementPerStatLevel;
    public static float DamagePerStatLevel => IsIntermediate ? .075f : IsProposed ? .05f : GameplayProgressionRules.DamagePerStatLevel;
    public static float MeleeBasicDamage => IsProposed ? 9f : 7f;
    public static float MageFireDamage => IsProposed ? 16f : 20f;
}
