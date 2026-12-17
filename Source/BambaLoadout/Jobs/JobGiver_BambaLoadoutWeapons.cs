using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using Verse.AI;

namespace BambaLoadout;

/// <summary>
/// Undrafted player humanlikes pick up their preferred primary (equip) and secondary (to inventory)
/// from unforbidden things in the home area. Never takes from other colonists. No weapon switching.
/// </summary>
public class JobGiver_BambaLoadoutWeapons : ThinkNode_JobGiver
{
	protected override Job TryGiveJob(Pawn pawn)
	{
		if (pawn.Drafted || pawn.Faction != Faction.OfPlayerSilentFail || !pawn.RaceProps.Humanlike || pawn.Map == null)
		{
			return null;
		}
		if (pawn.WorkTagIsDisabled(WorkTags.Violent) || !pawn.health.capacities.CapableOf(PawnCapacityDefOf.Manipulation))
		{
			return null;
		}
		Loadout loadout = CompBambaLoadout.Of(pawn)?.Loadout;
		if (loadout == null)
		{
			return null;
		}

		ThingWithComps held = pawn.equipment?.Primary;
		if (loadout.primary != null && held?.def != loadout.primary)
		{
			// Already carried (an inventory mod's loadout may have fetched it): swap it into the hands.
			if (pawn.inventory?.innerContainer.FirstOrDefault(t => t.def == loadout.primary) is ThingWithComps carried && EquipmentUtility.CanEquip(carried, pawn))
			{
				// The secondary goes back in the pack; anything else is dropped, as the Equip job would.
				if (held != null && held.def == loadout.secondary)
				{
					pawn.equipment.TryTransferEquipmentToContainer(held, pawn.inventory.innerContainer);
				}
				else
				{
					pawn.equipment.MakeRoomFor(carried);
				}
				if (pawn.equipment.Primary == null)
				{
					// One off the stack: equipping a whole stack of grenades would lose it all on the first throw.
					pawn.equipment.AddEquipment((ThingWithComps)pawn.inventory.innerContainer.Take(carried, 1));
				}
				return null;
			}
			Thing candidate = FindAvailable(pawn, loadout.primary);
			if (candidate != null)
			{
				if (held != null && held.def == loadout.secondary && pawn.inventory != null)
				{
					pawn.equipment.TryTransferEquipmentToContainer(held, pawn.inventory.innerContainer);
				}
				return JobMaker.MakeJob(JobDefOf.Equip, candidate);
			}
		}

		if (loadout.secondary != null && held?.def != loadout.secondary && pawn.inventory != null && pawn.inventory.Count(loadout.secondary) == 0)
		{
			Thing candidate = FindAvailable(pawn, loadout.secondary);
			if (candidate != null && LoadoutInventory.Fit(pawn, candidate, 1) > 0)
			{
				Job job = JobMaker.MakeJob(JobDefOf.TakeInventory, candidate);
				job.count = 1;
				return job;
			}
		}
		return null;
	}

	/// <summary>Best-quality spawned thing of the def in the home area the pawn may take.</summary>
	public static Thing FindAvailable(Pawn pawn, ThingDef def)
	{
		Map map = pawn.Map;
		List<Thing> things = map.listerThings.ThingsOfDef(def);
		Thing best = null;
		int bestQuality = -1;
		foreach (Thing thing in things)
		{
			if (!thing.Spawned || thing.IsForbidden(pawn) || !map.areaManager.Home[thing.Position])
			{
				continue;
			}
			if (thing.ParentHolder is Pawn_EquipmentTracker || thing.ParentHolder is Pawn_InventoryTracker)
			{
				continue;
			}
			CompBiocodable bio = thing.TryGetComp<CompBiocodable>();
			if (bio != null && bio.Biocoded && bio.CodedPawn != pawn)
			{
				continue;
			}
			if (thing is ThingWithComps twc && !EquipmentUtility.CanEquip(twc, pawn))
			{
				continue;
			}
			if (!pawn.CanReserveAndReach(thing, PathEndMode.ClosestTouch, Danger.Deadly))
			{
				continue;
			}
			int quality = thing.TryGetQuality(out QualityCategory q) ? (int)q : 0;
			if (best == null || quality > bestQuality)
			{
				best = thing;
				bestQuality = quality;
			}
		}
		return best;
	}
}
