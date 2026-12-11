namespace LicenseToKill;

using System.Collections.Generic;
using System.Reflection.Emit;

using ComfyLib;

using HarmonyLib;

using static PluginConfig;

[HarmonyPatch(typeof(Player))]
static class PlayerPatch {
  [HarmonyPostfix]
  [HarmonyPatch(nameof(Player.OnSpawned))]
  static void OnSpawnedPostfix(Player __instance) {
    if (__instance == Player.m_localPlayer) {
      HitManager.Clear();
    }
  }

  [HarmonyTranspiler]
  [HarmonyPatch(nameof(Player.OnDeath))]
  static IEnumerable<CodeInstruction> OnDeathTranspiler(
      IEnumerable<CodeInstruction> instructions, ILGenerator generator) {
    return new CodeMatcher(instructions, generator)
        .Start()
        .MatchStartForward(
            new CodeMatch(OpCodes.Ldarg_0),
            new CodeMatch(OpCodes.Ldfld, AccessTools.Field(typeof(Player), nameof(Player.m_skills))),
            new CodeMatch(OpCodes.Callvirt, AccessTools.Method(typeof(Skills), nameof(Skills.OnDeath))))
        .ThrowIfInvalid("Could not patch Player.OnDeath()! (skills-on-death)")
        .CreateLabelOffset(offset: 3, out Label skipSkillsOnDeathLabel)
        .ExtractLabels(out List<Label> skillsOnDeathLabels)
        .Insert(
            new CodeInstruction(OpCodes.Ldarg_0),
            new CodeInstruction(
                OpCodes.Call, AccessTools.Method(typeof(PlayerPatch), nameof(SkipSkillsOnDeathDelegate))),
            new CodeInstruction(OpCodes.Brtrue, skipSkillsOnDeathLabel))
        .AddLabels(skillsOnDeathLabels)
        .MatchStartForward(
            new CodeMatch(OpCodes.Ldarg_0),
            new CodeMatch(OpCodes.Ldc_R4, 0f),
            new CodeMatch(OpCodes.Stfld, AccessTools.Field(typeof(Player), nameof(Player.m_timeSinceDeath))))
        .ThrowIfInvalid("Could not patch Player.OnDeath()! (time-since-death)")
        .Advance(offset: 2)
        .ExtractLabels(out List<Label> timeSinceDeathLabels)
        .Insert(
            new CodeInstruction(OpCodes.Ldarg_0),
            new CodeInstruction(
                OpCodes.Call, AccessTools.Method(typeof(PlayerPatch), nameof(GetTimeSinceDeathDelegate))))
        .AddLabels(timeSinceDeathLabels)
        .InstructionEnumeration();
  }

  static bool SkipSkillsOnDeathDelegate(Player player) {
    if (IsModEnabled.Value && player == Player.m_localPlayer && HitManager.IsPvPDeath()) {
      LicenseToKill.LogInfo("Player died due to PvP, skipping skill drain.");
      return true;
    }

    return false;
  }

  static float GetTimeSinceDeathDelegate(float timeSinceDeath, Player player) {
    if (player != Player.m_localPlayer) {
      return timeSinceDeath;
    }

    bool isPvpDeath = IsModEnabled.Value && HitManager.IsPvPDeath();
    HitManager.Clear();

    return isPvpDeath ? player.m_timeSinceDeath : timeSinceDeath;
  }
}
