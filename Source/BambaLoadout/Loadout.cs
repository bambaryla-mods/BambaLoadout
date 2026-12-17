using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace BambaLoadout;

/// <summary>A pawn's preferences: what to hold, carry and wear. The apparel policy stays the gate; this is the wish list.</summary>
public class Loadout : IExposable
{
	public ThingDef primary;
	public ThingDef secondary;
	public ThingDef support;
	public int supportCount = 1;
	public int ammoMagazines = 2;
	public Dictionary<string, ThingDef> apparel = new Dictionary<string, ThingDef>();

	public ThingDef ApparelFor(LoadoutSlot slot)
	{
		return slot != null && apparel.TryGetValue(slot.Id, out ThingDef def) ? def : null;
	}

	/// <summary>
	/// Set a preference. The item is written into every slot it covers (a marine suit fills Armor and Vest),
	/// and every other preference that cannot be worn together with it is removed, so the set of
	/// preferences is always wearable at once and the optimizer never flips between two items.
	/// Clearing a slot removes that item from all the slots it occupied.
	/// </summary>
	public void SetApparel(LoadoutSlot slot, ThingDef def)
	{
		if (slot == null)
		{
			return;
		}
		if (def == null)
		{
			ThingDef current = ApparelFor(slot);
			if (current != null)
			{
				RemoveDef(current);
			}
			return;
		}
		foreach (ThingDef other in apparel.Values.Distinct().ToList())
		{
			if (other != def && !ApparelUtility.CanWearTogether(def, other, BodyDefOf.Human))
			{
				RemoveDef(other);
			}
		}
		foreach (LoadoutSlot s in LoadoutSlotCatalog.All)
		{
			if (s.Fits(def))
			{
				apparel[s.Id] = def;
			}
		}
	}

	private void RemoveDef(ThingDef def)
	{
		foreach (string key in apparel.Where(p => p.Value == def).Select(p => p.Key).ToList())
		{
			apparel.Remove(key);
		}
	}

	/// <summary>True when this def is one of the preferences.</summary>
	public bool Prefers(ThingDef apparelDef)
	{
		return apparelDef != null && apparel.ContainsValue(apparelDef);
	}

	public Loadout Copy()
	{
		return new Loadout
		{
			primary = primary,
			secondary = secondary,
			support = support,
			supportCount = supportCount,
			ammoMagazines = ammoMagazines,
			apparel = new Dictionary<string, ThingDef>(apparel),
		};
	}

	public void ExposeData()
	{
		Scribe_Defs.Look(ref primary, "primary");
		Scribe_Defs.Look(ref secondary, "secondary");
		Scribe_Defs.Look(ref support, "support");
		Scribe_Values.Look(ref supportCount, "supportCount", 1);
		Scribe_Values.Look(ref ammoMagazines, "ammoMagazines", 2);
		Scribe_Collections.Look(ref apparel, "apparel", LookMode.Value, LookMode.Def);
		if (Scribe.mode == LoadSaveMode.PostLoadInit)
		{
			apparel ??= new Dictionary<string, ThingDef>();
			// A def from a removed mod loads as null: the slot simply reads blank.
			List<string> dead = new List<string>();
			foreach (KeyValuePair<string, ThingDef> pair in apparel)
			{
				if (pair.Value == null)
				{
					dead.Add(pair.Key);
				}
			}
			foreach (string key in dead)
			{
				apparel.Remove(key);
			}
		}
	}
}
