using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;

namespace BambaLoadout;

/// <summary>Keeps the support item at the loadout's count, fetching from storage when idle.</summary>
public class JobGiver_BambaLoadoutItems : ThinkNode_JobGiver
{
	protected override Job TryGiveJob(Pawn pawn)
	{
		if (pawn.Drafted || pawn.Faction != Faction.OfPlayerSilentFail || !pawn.RaceProps.Humanlike || pawn.Map == null || pawn.inventory == null)
		{
			return null;
		}
		if (!pawn.health.capacities.CapableOf(PawnCapacityDefOf.Manipulation))
		{
			return null;
		}
		Loadout loadout = CompBambaLoadout.Of(pawn)?.Loadout;
		ThingDef def = loadout?.support;
		if (def == null)
		{
			return null;
		}
		int shortfall = loadout.supportCount - pawn.inventory.Count(def);
		if (shortfall <= 0)
		{
			return null;
		}
		List<Thing> found = RefuelWorkGiverUtility.FindEnoughReservableThings(pawn, pawn.Position, new IntRange(1, shortfall),
			t => t.def == def && t.IsInAnyStorage() && !t.IsForbidden(pawn));
		if (found.NullOrEmpty())
		{
			return null;
		}
		int count = LoadoutInventory.Fit(pawn, found[0], System.Math.Min(shortfall, found[0].stackCount));
		if (count <= 0)
		{
			return null;
		}
		Job job = JobMaker.MakeJob(JobDefOf.TakeCountToInventory, found[0]);
		job.count = count;
		return job;
	}
}
