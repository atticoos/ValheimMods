namespace LicenseToKill;

using UnityEngine;

using static PluginConfig;

public static class HitManager {
  public const float PvPHitWindowSeconds = 15f;

  public static float LastPvPHitTime { get; private set; } = float.NegativeInfinity;

  public static void RecordPvPHit(Character victim, Player attacker) {
    if (IsModEnabled.Value && victim == Player.m_localPlayer && attacker != Player.m_localPlayer) {
      LastPvPHitTime = Time.time;
    }
  }

  public static bool IsPvPDeath() {
    return (Time.time - LastPvPHitTime) <= PvPHitWindowSeconds;
  }

  public static void Clear() {
    LastPvPHitTime = float.NegativeInfinity;
  }
}
