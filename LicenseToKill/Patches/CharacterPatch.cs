namespace LicenseToKill;

using System.Collections.Generic;
using System.Reflection.Emit;

using ComfyLib;

using HarmonyLib;

[HarmonyPatch(typeof(Character))]
static class CharacterPatch {
  [HarmonyTranspiler]
  [HarmonyPatch(nameof(Character.RPC_Damage))]
  static IEnumerable<CodeInstruction> RPC_DamageTranspiler(IEnumerable<CodeInstruction> instructions) {
    return new CodeMatcher(instructions)
        .Start()
        .MatchStartForward(
            new CodeMatch(OpCodes.Isinst, typeof(Player)),
            new CodeMatch(OpCodes.Stloc_1),
            new CodeMatch(OpCodes.Ldloc_1),
            new CodeMatch(OpCodes.Brfalse),
            new CodeMatch(OpCodes.Ldsfld, AccessTools.Field(typeof(ZDOVars), nameof(ZDOVars.s_attackers))))
        .ThrowIfInvalid("Could not patch Character.RPC_Damage()! (s-attackers)")
        .Advance(offset: 4)
        .ExtractLabels(out List<Label> sAttackersLabels)
        .Insert(
            new CodeInstruction(OpCodes.Ldarg_0),
            new CodeInstruction(OpCodes.Ldloc_1),
            new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(HitManager), nameof(HitManager.RecordPvPHit))))
        .AddLabels(sAttackersLabels)
        .InstructionEnumeration();
  }
}
