using HarmonyLib;
using RimWorld;
using Verse;

namespace BambaLoadout;

/// <summary>The loadout's preferred apparel scores far above anything else. The policy filter still runs first in vanilla.</summary>
[HarmonyPatch(typeof(JobGiver_OptimizeApparel), nameof(JobGiver_OptimizeApparel.ApparelScoreRaw))]
public static class Patch_ApparelScore
{
	public static void Postfix(Pawn pawn, Apparel ap, ref float __result)
	{
		CompBambaLoadout comp = CompBambaLoadout.Of(pawn);
		if (comp == null || ap == null)
		{
			return;
		}
		__result += LoadoutRules.ApparelScoreBonus(comp.Loadout.Prefers(ap.def));
	}
}
