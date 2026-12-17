using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace BambaLoadout;

/// <summary>
/// The seven named slots plus one generic slot for every other (layer, body part group) pair
/// that some loaded apparel def occupies, so modded layers show up without patches. Built on first use.
/// </summary>
public static class LoadoutSlotCatalog
{
	private static List<LoadoutSlot> all;

	public static List<LoadoutSlot> All => all ??= Build();

	public static LoadoutSlot ById(string id) => All.FirstOrDefault(s => s.Id == id);

	/// <summary>First named slot the apparel fits, else the first generic one, else null.</summary>
	public static LoadoutSlot SlotFor(ThingDef apparel)
	{
		return All.FirstOrDefault(s => s.named && s.Fits(apparel)) ?? All.FirstOrDefault(s => s.Fits(apparel));
	}

	public static bool Fits(ThingDef apparel, LoadoutSlot slot) => slot != null && slot.Fits(apparel);

	private static List<LoadoutSlot> Build()
	{
		BodyPartGroupDef waist = DefDatabase<BodyPartGroupDef>.GetNamedSilentFail("Waist");
		List<LoadoutSlot> slots = new List<LoadoutSlot>
		{
			Named(ApparelLayerDefOf.Overhead, "BambaLoadout_Slot_Helmet", BodyPartGroupDefOf.UpperHead, BodyPartGroupDefOf.FullHead),
			Named(ApparelLayerDefOf.EyeCover, "BambaLoadout_Slot_Eyewear", BodyPartGroupDefOf.Eyes),
			Named(ApparelLayerDefOf.Shell, "BambaLoadout_Slot_Armor", BodyPartGroupDefOf.Torso),
			Named(ApparelLayerDefOf.Middle, "BambaLoadout_Slot_Vest", BodyPartGroupDefOf.Torso),
			Named(ApparelLayerDefOf.OnSkin, "BambaLoadout_Slot_Shirt", BodyPartGroupDefOf.Torso),
			Named(ApparelLayerDefOf.OnSkin, "BambaLoadout_Slot_Pants", BodyPartGroupDefOf.Legs),
		};
		if (waist != null)
		{
			slots.Add(Named(ApparelLayerDefOf.Belt, "BambaLoadout_Slot_Belt", waist));
		}
		slots.RemoveAll(s => s.groups.Any(g => g == null));

		// Generic slots for every other occupied (layer, group) pair.
		foreach (ThingDef def in DefDatabase<ThingDef>.AllDefsListForReading)
		{
			if (!def.IsApparel || def.apparel.layers.NullOrEmpty() || def.apparel.bodyPartGroups.NullOrEmpty())
			{
				continue;
			}
			if (slots.Any(s => s.Fits(def)))
			{
				continue;
			}
			foreach (ApparelLayerDef layer in def.apparel.layers)
			{
				foreach (BodyPartGroupDef group in def.apparel.bodyPartGroups)
				{
					if (slots.Any(s => s.layer == layer && s.groups.Contains(group)))
					{
						continue;
					}
					slots.Add(new LoadoutSlot
					{
						layer = layer,
						groups = new List<BodyPartGroupDef> { group },
						label = group.LabelCap,
						tooltip = layer.LabelCap + " / " + group.LabelCap,
						named = false,
					});
				}
			}
		}
		return slots;
	}

	private static LoadoutSlot Named(ApparelLayerDef layer, string labelKey, params BodyPartGroupDef[] groups)
	{
		return new LoadoutSlot
		{
			layer = layer,
			groups = groups.ToList(),
			label = labelKey.Translate(),
			named = true,
		};
	}
}
