using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace BambaLoadout;

/// <summary>
/// The Loadout tab: weapons, support and ammo on the left; the pawn's portrait with apparel slots around it in the middle;
/// what the apparel policy allows for the selected slot on the right. Policy = allowed, loadout = preferred.
/// </summary>
public class ITab_BambaLoadout : ITab
{
	private const float Pad = 10f;
	private const float SlotW = 190f;
	private const float SlotH = 48f;
	private const float DollSlot = 92f;
	private const float DollGap = 8f;
	private const float LabelH = 20f;

	private string selectedSlotId;
	private Vector2 allowedScroll;
	private Vector2 dollScroll;

	public ITab_BambaLoadout()
	{
		size = new Vector2(960f, 640f);
		labelKey = "BambaLoadout_TabLoadout";
	}

	public override bool IsVisible
	{
		get
		{
			Pawn pawn = SelPawn;
			return pawn != null && pawn.RaceProps.Humanlike && pawn.Faction == Faction.OfPlayerSilentFail && pawn.HostFaction == null && CompBambaLoadout.Of(pawn) != null && pawn.Map != null;
		}
	}

	protected override void FillTab()
	{
		Pawn pawn = SelPawn;
		Loadout loadout = CompBambaLoadout.Of(pawn)?.Loadout;
		if (pawn == null || loadout == null)
		{
			return;
		}
		Rect outer = new Rect(0f, 0f, size.x, size.y).ContractedBy(Pad);
		Text.Font = GameFont.Small;

		Rect left = new Rect(outer.x, outer.y, SlotW, outer.height - 40f);
		Rect centre = new Rect(left.xMax + Pad, outer.y, 430f, outer.height - 40f);
		Rect right = new Rect(centre.xMax + Pad, outer.y, outer.xMax - centre.xMax - Pad, outer.height - 40f);
		Rect footer = new Rect(outer.x, outer.yMax - 32f, outer.width, 32f);

		DrawLeftColumn(left, pawn, loadout);
		DrawDoll(centre, pawn, loadout);
		DrawAllowed(right, pawn, loadout);
		DrawFooter(footer, pawn, loadout);
	}

	// ---- left column: weapons, support, ammo ----

	private void DrawLeftColumn(Rect rect, Pawn pawn, Loadout loadout)
	{
		float y = rect.y;
		ThingWithComps held = pawn.equipment?.Primary;

		y = DrawTitle(rect, y, "BambaLoadout_Slot_Primary".Translate());
		DrawItemBox(new Rect(rect.x, y, rect.width, SlotH), loadout.primary,
			held != null && held.def == loadout.primary ? "BambaLoadout_Status_Held".Translate() : (loadout.primary == null ? null : AvailabilityWord(pawn, loadout.primary)),
			() => PickDef(WeaponDefs(), d => { loadout.primary = d; LoadoutInventory.Changed(pawn); }));
		y += SlotH + 6f;

		y = DrawTitle(rect, y, "BambaLoadout_Slot_Secondary".Translate());
		DrawItemBox(new Rect(rect.x, y, rect.width, SlotH), loadout.secondary,
			loadout.secondary != null && pawn.inventory?.Count(loadout.secondary) > 0 ? "BambaLoadout_Status_Carried".Translate() : (loadout.secondary == null ? null : AvailabilityWord(pawn, loadout.secondary)),
			() => PickDef(WeaponDefs(), d => { loadout.secondary = d; LoadoutInventory.Changed(pawn); }));
		y += SlotH + 6f;

		y = DrawTitle(rect, y, "BambaLoadout_Slot_Support".Translate());
		DrawItemBox(new Rect(rect.x, y, rect.width - 44f, SlotH), loadout.support,
			loadout.support == null ? null : "BambaLoadout_Status_Has".Translate(pawn.inventory?.Count(loadout.support) ?? 0),
			() => PickDef(SupportDefs(), d => { loadout.support = d; LoadoutInventory.Changed(pawn); }));
		Widgets.Dropdown(new Rect(rect.xMax - 40f, y, 40f, SlotH), loadout, l => l.supportCount, l => CountOptions(l, 1, 10, (lo, v) => { lo.supportCount = v; LoadoutInventory.Changed(pawn); }), loadout.supportCount.ToString());
		y += SlotH + 6f;

		// The Ammo box exists only when an ammo mod has registered a source.
		if (LoadoutAmmo.Source == null)
		{
			return;
		}
		y = DrawTitle(rect, y, "BambaLoadout_Slot_Ammo".Translate());
		AmmoInfo weapon = LoadoutAmmo.Source(pawn);
		Rect ammoRect = new Rect(rect.x, y, rect.width, SlotH);
		Widgets.DrawMenuSection(ammoRect);
		if (weapon == null)
		{
			Text.Anchor = TextAnchor.MiddleCenter;
			GUI.color = Color.gray;
			Widgets.Label(ammoRect, "BambaLoadout_NoAmmoWeapon".Translate());
			GUI.color = Color.white;
			Text.Anchor = TextAnchor.UpperLeft;
		}
		else
		{
			Rect icon = new Rect(ammoRect.x + 4f, ammoRect.y + 4f, SlotH - 8f, SlotH - 8f);
			Widgets.ThingIcon(icon, weapon.def);
			Rect label = new Rect(icon.xMax + 4f, ammoRect.y + 2f, ammoRect.width - icon.width - 8f, SlotH - 4f);
			Text.Font = GameFont.Tiny;
			Widgets.Label(label, weapon.def.LabelCap + "\n" + "BambaLoadout_Status_Has".Translate(weapon.carried));
			Text.Font = GameFont.Small;
			TooltipHandler.TipRegion(ammoRect, "BambaLoadout_Magazines".Translate(loadout.ammoMagazines, loadout.ammoMagazines * weapon.magazineSize));
		}
		y += SlotH + 2f;
		Widgets.Dropdown(new Rect(rect.x, y, rect.width, 24f), loadout, l => l.ammoMagazines, l => CountOptions(l, 1, 6, (lo, v) => { lo.ammoMagazines = v; LoadoutInventory.Changed(pawn); }),
			"BambaLoadout_Magazines".Translate(loadout.ammoMagazines, weapon == null ? 0 : loadout.ammoMagazines * weapon.magazineSize));
	}

	private static float DrawTitle(Rect rect, float y, string title)
	{
		Text.Font = GameFont.Tiny;
		GUI.color = new Color(0.85f, 0.76f, 0.54f);
		Widgets.Label(new Rect(rect.x, y, rect.width, 18f), title.ToUpper());
		GUI.color = Color.white;
		Text.Font = GameFont.Small;
		return y + 18f;
	}

	private void DrawItemBox(Rect rect, ThingDef def, string status, System.Action onClick)
	{
		Widgets.DrawMenuSection(rect);
		if (def == null)
		{
			Text.Anchor = TextAnchor.MiddleCenter;
			GUI.color = Color.gray;
			Widgets.Label(rect, "BambaLoadout_NoPreference".Translate());
			GUI.color = Color.white;
			Text.Anchor = TextAnchor.UpperLeft;
		}
		else
		{
			Rect icon = new Rect(rect.x + 4f, rect.y + 4f, rect.height - 8f, rect.height - 8f);
			Widgets.ThingIcon(icon, def);
			Rect label = new Rect(icon.xMax + 4f, rect.y + 2f, rect.width - icon.width - 8f, rect.height - 4f);
			Text.Font = GameFont.Tiny;
			Widgets.Label(label, def.LabelCap + (status.NullOrEmpty() ? "" : "\n" + status));
			Text.Font = GameFont.Small;
			TooltipHandler.TipRegion(rect, def.description);
		}
		Widgets.DrawHighlightIfMouseover(rect);
		if (Widgets.ButtonInvisible(rect))
		{
			onClick();
		}
	}

	private static IEnumerable<Widgets.DropdownMenuElement<int>> CountOptions(Loadout loadout, int min, int max, System.Action<Loadout, int> set)
	{
		for (int i = min; i <= max; i++)
		{
			int v = i;
			yield return new Widgets.DropdownMenuElement<int>
			{
				option = new FloatMenuOption(v.ToString(), () => set(loadout, v)),
				payload = v,
			};
		}
	}

	private static IEnumerable<ThingDef> WeaponDefs()
	{
		return DefDatabase<ThingDef>.AllDefsListForReading
			.Where(d => d.IsWeapon && d.equipmentType == EquipmentType.Primary && !d.destroyOnDrop && d.PlayerAcquirable)
			.OrderBy(d => d.label);
	}

	private static IEnumerable<ThingDef> SupportDefs()
	{
		return DefDatabase<ThingDef>.AllDefsListForReading
			.Where(d => d.stackLimit > 1 && d.thingCategories != null && d.thingCategories.Any(c => c.defName == "Grenades" || c.defName == "Drugs" || c.Parents.Any(p => p.defName == "Drugs")))
			.OrderBy(d => d.label);
	}

	private static void PickDef(IEnumerable<ThingDef> defs, System.Action<ThingDef> set)
	{
		List<FloatMenuOption> options = new List<FloatMenuOption>
		{
			new FloatMenuOption("BambaLoadout_Clear".Translate(), () => set(null)),
		};
		foreach (ThingDef def in defs)
		{
			ThingDef captured = def;
			options.Add(new FloatMenuOption(def.LabelCap, () => set(captured), def));
		}
		Find.WindowStack.Add(new FloatMenu(options));
	}

	private static string AvailabilityWord(Pawn pawn, ThingDef def)
	{
		return AnyAvailable(pawn, def) ? null : "BambaLoadout_Status_NoneAvailable".Translate();
	}

	// ---- centre: paper doll ----

	private void DrawDoll(Rect rect, Pawn pawn, Loadout loadout)
	{
		Widgets.DrawMenuSection(rect);
		// Lay out every slot first; mods that add layers (Combat Extended's webbing, backpack, ...) can need more rows than fit.
		Rect view = new Rect(0f, 0f, rect.width - 16f, rect.height);
		Rect portrait = new Rect(view.center.x - 80f, view.y + 16f, 160f, 250f);
		List<LoadoutSlot> slots = LoadoutSlotCatalog.All;
		List<Rect> boxes = new List<Rect>(slots.Count);
		int genericIndex = 0;
		foreach (LoadoutSlot slot in slots)
		{
			Rect box = SlotRect(slot, view, portrait, ref genericIndex);
			boxes.Add(box);
			view.height = Mathf.Max(view.height, box.yMax + DollGap);
		}

		Widgets.BeginScrollView(rect, ref dollScroll, view);
		GUI.DrawTexture(portrait, PortraitsCache.Get(pawn, new Vector2(160f, 250f), Rot4.South));
		for (int i = 0; i < slots.Count; i++)
		{
			DrawDollSlot(boxes[i], slots[i], pawn, loadout);
		}
		Widgets.EndScrollView();
	}

	private static Rect SlotRect(LoadoutSlot slot, Rect rect, Rect portrait, ref int genericIndex)
	{
		float lx = rect.x + DollGap;
		float rx = rect.xMax - DollSlot - DollGap;
		float step = DollSlot + DollGap;
		switch (slot.named ? slot.label.ToString() : "")
		{
			case var s when s == "BambaLoadout_Slot_Helmet".Translate().ToString(): return new Rect(lx, portrait.y, DollSlot, DollSlot);
			case var s when s == "BambaLoadout_Slot_Eyewear".Translate().ToString(): return new Rect(rx, portrait.y, DollSlot, DollSlot);
			case var s when s == "BambaLoadout_Slot_Shirt".Translate().ToString(): return new Rect(lx, portrait.y + step, DollSlot, DollSlot);
			case var s when s == "BambaLoadout_Slot_Armor".Translate().ToString(): return new Rect(rx, portrait.y + step, DollSlot, DollSlot);
			case var s when s == "BambaLoadout_Slot_Vest".Translate().ToString(): return new Rect(lx, portrait.y + 2f * step, DollSlot, DollSlot);
			case var s when s == "BambaLoadout_Slot_Belt".Translate().ToString(): return new Rect(rx, portrait.y + 2f * step, DollSlot, DollSlot);
			case var s when s == "BambaLoadout_Slot_Pants".Translate().ToString(): return new Rect(lx, portrait.y + 3f * step, DollSlot, DollSlot);
			default:
			{
				int i = genericIndex++;
				float x = rect.x + DollGap + step + (i % 3) * step;
				float y = portrait.y + 3f * step + (i / 3) * step;
				return new Rect(x, y, DollSlot, DollSlot);
			}
		}
	}

	private void DrawDollSlot(Rect box, LoadoutSlot slot, Pawn pawn, Loadout loadout)
	{
		ThingDef pref = loadout.ApparelFor(slot);
		bool selected = selectedSlotId == slot.Id;
		Widgets.DrawBoxSolid(box, new Color(0.12f, 0.12f, 0.12f, 0.9f));
		Widgets.DrawBox(box, selected ? 2 : 1, selected ? BaseContent.YellowTex : null);

		Text.Font = GameFont.Tiny;
		Text.Anchor = TextAnchor.UpperCenter;
		Widgets.Label(new Rect(box.x + 2f, box.y + 2f, box.width - 4f, LabelH), slot.label);
		TooltipHandler.TipRegion(box, slot.tooltip ?? slot.label);
		if (pref != null)
		{
			Widgets.ThingIcon(new Rect(box.center.x - 20f, box.y + LabelH + 4f, 40f, 40f), pref);
			SlotStatus status = LoadoutRules.StatusOf(true, pawn.apparel?.WornApparel.Any(a => a.def == pref) == true,
				pawn.outfits?.CurrentApparelPolicy?.filter.Allows(pref) ?? true, AnyAvailable(pawn, pref));
			GUI.color = StatusColor(status);
			Widgets.Label(new Rect(box.x, box.yMax - LabelH, box.width, LabelH), StatusWord(status));
			GUI.color = Color.white;
			TooltipHandler.TipRegion(box, (slot.tooltip ?? slot.label) + "\n" + pref.LabelCap);
		}
		else
		{
			GUI.color = Color.gray;
			Widgets.Label(new Rect(box.x, box.center.y - 7f, box.width, LabelH), "-");
			GUI.color = Color.white;
		}
		Text.Anchor = TextAnchor.UpperLeft;
		Text.Font = GameFont.Small;

		Widgets.DrawHighlightIfMouseover(box);
		if (Widgets.ButtonInvisible(box))
		{
			selectedSlotId = slot.Id;
			allowedScroll = Vector2.zero;
		}
	}

	private static string StatusWord(SlotStatus status)
	{
		return status switch
		{
			SlotStatus.Wearing => "BambaLoadout_Status_Wearing".Translate(),
			SlotStatus.NoneAvailable => "BambaLoadout_Status_NoneAvailable".Translate(),
			SlotStatus.NotAllowed => "BambaLoadout_Status_NotAllowed".Translate(),
			_ => "",
		};
	}

	private static Color StatusColor(SlotStatus status)
	{
		return status switch
		{
			SlotStatus.Wearing => new Color(0.5f, 0.75f, 0.5f),
			SlotStatus.NoneAvailable => new Color(0.85f, 0.63f, 0.36f),
			SlotStatus.NotAllowed => new Color(0.85f, 0.48f, 0.48f),
			_ => Color.gray,
		};
	}

	public static bool AnyAvailable(Pawn pawn, ThingDef def)
	{
		Map map = pawn.Map;
		if (map == null || def == null)
		{
			return false;
		}
		foreach (Thing thing in map.listerThings.ThingsOfDef(def))
		{
			if (thing.Spawned && !thing.IsForbidden(pawn) && map.areaManager.Home[thing.Position])
			{
				return true;
			}
		}
		return false;
	}

	// ---- right column: allowed list for the selected slot ----

	private void DrawAllowed(Rect rect, Pawn pawn, Loadout loadout)
	{
		Widgets.DrawMenuSection(rect);
		LoadoutSlot slot = selectedSlotId == null ? null : LoadoutSlotCatalog.ById(selectedSlotId);
		Rect inner = rect.ContractedBy(4f);
		if (slot == null)
		{
			GUI.color = Color.gray;
			Widgets.Label(inner, "BambaLoadout_SelectSlotHint".Translate());
			GUI.color = Color.white;
			return;
		}
		Text.Font = GameFont.Tiny;
		Widgets.Label(new Rect(inner.x, inner.y, inner.width, 18f), "BambaLoadout_AllowedFor".Translate(slot.label));
		Text.Font = GameFont.Small;

		ThingFilter filter = pawn.outfits?.CurrentApparelPolicy?.filter;
		ThingDef pref = loadout.ApparelFor(slot);
		List<ThingDef> defs = DefDatabase<ThingDef>.AllDefsListForReading.Where(d => d.IsApparel && slot.Fits(d)).OrderBy(d => d.label).ToList();

		Rect clearRect = new Rect(inner.x, inner.y + 20f, inner.width, 22f);
		if (Widgets.ButtonText(clearRect, "BambaLoadout_Clear".Translate()))
		{
			loadout.SetApparel(slot, null);
		}

		Rect listRect = new Rect(inner.x, clearRect.yMax + 4f, inner.width, inner.yMax - clearRect.yMax - 4f);
		Rect view = new Rect(0f, 0f, listRect.width - 16f, defs.Count * 24f);
		Widgets.BeginScrollView(listRect, ref allowedScroll, view);
		float y = 0f;
		foreach (ThingDef def in defs)
		{
			Rect row = new Rect(0f, y, view.width, 24f);
			bool allowed = filter == null || filter.Allows(def);
			if (def == pref)
			{
				Widgets.DrawHighlightSelected(row);
			}
			Widgets.ThingIcon(new Rect(row.x, row.y, 24f, 24f), def);
			GUI.color = allowed ? Color.white : Color.gray;
			Text.Anchor = TextAnchor.MiddleLeft;
			string rowLabel = allowed ? def.LabelCap.ToString() : def.LabelCap.ToString() + " (" + "BambaLoadout_ExcludedByPolicy".Translate().ToString() + ")";
			Widgets.Label(new Rect(row.x + 28f, row.y, row.width - 28f, row.height), rowLabel);
			Text.Anchor = TextAnchor.UpperLeft;
			GUI.color = Color.white;
			if (allowed)
			{
				Widgets.DrawHighlightIfMouseover(row);
				if (Widgets.ButtonInvisible(row))
				{
					loadout.SetApparel(slot, def);
				}
			}
			y += 24f;
		}
		Widgets.EndScrollView();
	}

	// ---- footer ----

	private void DrawFooter(Rect rect, Pawn pawn, Loadout loadout)
	{
		Text.Anchor = TextAnchor.MiddleLeft;
		string policy = pawn.outfits?.CurrentApparelPolicy?.label ?? "-";
		Widgets.Label(new Rect(rect.x, rect.y, rect.width - 180f, rect.height), "BambaLoadout_Policy".Translate(policy));
		Text.Anchor = TextAnchor.UpperLeft;
		if (Widgets.ButtonText(new Rect(rect.xMax - 170f, rect.y + 4f, 170f, 24f), "BambaLoadout_CopyLoadoutTo".Translate()))
		{
			List<FloatMenuOption> options = new List<FloatMenuOption>();
			foreach (Pawn other in pawn.Map.mapPawns.FreeColonists.Where(p => p != pawn))
			{
				CompBambaLoadout target = CompBambaLoadout.Of(other);
				if (target == null)
				{
					continue;
				}
				Pawn captured = other;
				options.Add(new FloatMenuOption(other.LabelShortCap, () => { CompBambaLoadout.Of(captured).SetLoadout(loadout.Copy()); LoadoutInventory.Changed(captured); }));
			}
			if (options.Count == 0)
			{
				options.Add(new FloatMenuOption("-", null));
			}
			Find.WindowStack.Add(new FloatMenu(options));
		}
	}
}
