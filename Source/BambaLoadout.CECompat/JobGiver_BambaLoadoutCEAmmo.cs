using System;
using System.Collections.Generic;
using CombatExtended;
using RimWorld;
using Verse;
using Verse.AI;

namespace BambaLoadout.CECompat;

/// <summary>Off duty: fetch the loadout's CE ammo from storage up to its magazine count (spares, plus a full magazine in the gun).</summary>
public class JobGiver_BambaLoadoutCEAmmo : ThinkNode_JobGiver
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
		if (loadout == null || !CECompat.AmmoWant(pawn, loadout, out AmmoDef ammo, out int rounds, out int loaded))
		{
			return null;
		}
		// Counted as CE counts its loadout slot (loaded rounds included), or CE would drop what this fetches.
		int shortfall = CECompat.WantedRounds(loadout, rounds, loaded) - CECompat.CarriedRounds(pawn, ammo);
		if (shortfall <= 0)
		{
			return null;
		}
		List<Thing> found = RefuelWorkGiverUtility.FindEnoughReservableThings(pawn, pawn.Position, new IntRange(1, shortfall),
			t => t.def == ammo && t.IsInAnyStorage() && !t.IsForbidden(pawn));
		if (found.NullOrEmpty())
		{
			return null;
		}
		int count = LoadoutInventory.Fit(pawn, found[0], Math.Min(shortfall, found[0].stackCount));
		if (count <= 0)
		{
			return null;
		}
		Job job = JobMaker.MakeJob(JobDefOf.TakeCountToInventory, found[0]);
		job.count = count;
		return job;
	}
}
