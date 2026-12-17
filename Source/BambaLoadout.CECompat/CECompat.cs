using System;
using System.Collections.Generic;
using CombatExtended;
using HarmonyLib;
using Verse;

namespace BambaLoadout.CECompat;

/// <summary>
/// Loaded only when Combat Extended is active. The Ammo box and ammo fetching use CE ammo, fetching respects CE weight
/// and bulk, and the loadout's weapons, support item and ammo are mirrored into the pawn's CE loadout (see CEMirror).
/// </summary>
[StaticConstructorOnStartup]
public static class CECompat
{
	static CECompat()
	{
		LoadoutAmmo.Source = pawn =>
		{
			return AmmoWant(pawn, CompBambaLoadout.Of(pawn)?.Loadout, out AmmoDef ammo, out int rounds, out _)
				? new AmmoInfo { def = ammo, carried = pawn.inventory?.Count(ammo) ?? 0, magazineSize = rounds }
				: null;
		};
		LoadoutInventory.Fit = Fit;
		LoadoutInventory.Changed = _ => Current.Game?.GetComponent<CEMirror>()?.Sync();

		// CE's GetExcessThing throws KeyNotFoundException when a generic slot (e.g. drugs) and a specific slot cover the
		// same def and the pawn has no hold records. Treat that as "nothing to drop" instead of an error on every think.
		new Harmony("bambaryla.bambaloadout.ce").Patch(
			AccessTools.Method("CombatExtended.Utility_HoldTracker:GetExcessThing"),
			finalizer: new HarmonyMethod(typeof(CECompat), nameof(GetExcessThingFinalizer)));
	}

	private static Exception GetExcessThingFinalizer(Exception __exception, ref bool __result)
	{
		if (__exception is KeyNotFoundException)
		{
			__result = false;
			return null;
		}
		return __exception;
	}

	/// <summary>
	/// The ammo the loadout wants: for the preferred primary when it is not in hand yet (its first ammo type), else for
	/// the held gun (the type it is set to load). Rounds per magazine are sized the way CE sizes generated ammo, so guns
	/// without a magazine (bows, launchers) still get a sensible count; loaded is what the gun's magazine holds (0 without
	/// one). False when the gun takes no ammo or CE's ammo system is off. The Ammo box, the ammo fetching and the CE
	/// mirror all use this, so they never disagree.
	/// </summary>
	public static bool AmmoWant(Pawn pawn, Loadout loadout, out AmmoDef ammo, out int roundsPerMagazine, out int loaded)
	{
		ammo = null;
		roundsPerMagazine = 0;
		loaded = 0;
		ThingWithComps held = pawn.equipment?.Primary;
		if (loadout?.primary != null && held?.def != loadout.primary)
		{
			CompProperties_AmmoUser props = loadout.primary.GetCompProperties<CompProperties_AmmoUser>();
			AmmoSetDef set = props?.ammoSet;
			if (set == null || set.ammoTypes.NullOrEmpty() || !AmmoUtility.IsAmmoSystemActive(set))
			{
				return false;
			}
			ammo = set.ammoTypes[0].ammo;
			roundsPerMagazine = Math.Max(Math.Max(props.AmmoGenPerMagOverride, props.magazineSize), 1);
			loaded = Math.Max(props.magazineSize, 0);
		}
		else
		{
			CompAmmoUser comp = held?.GetComp<CompAmmoUser>();
			if (comp == null || !comp.UseAmmo)
			{
				return false;
			}
			ammo = comp.SelectedAmmo ?? comp.CurrentAmmo;
			roundsPerMagazine = Math.Max(Math.Max(comp.MagSizeOverride, comp.MagSize), 1);
			loaded = Math.Max(comp.MagSize, 0);
		}
		return ammo != null;
	}

	/// <summary>Rounds of this ammo the loadout wants in total, counted the way CE counts them (spares plus one loaded magazine).</summary>
	public static int WantedRounds(Loadout loadout, int roundsPerMagazine, int loaded)
	{
		return loadout.ammoMagazines * roundsPerMagazine + loaded;
	}

	/// <summary>Rounds the pawn has, counted the way CE's loadout counts them: in the pack plus loaded in the held and carried guns.</summary>
	public static int CarriedRounds(Pawn pawn, AmmoDef ammo)
	{
		int rounds = pawn.inventory?.Count(ammo) ?? 0;
		rounds += LoadedRounds(pawn.equipment?.Primary, ammo);
		if (pawn.inventory != null)
		{
			foreach (Thing thing in pawn.inventory.innerContainer)
			{
				rounds += LoadedRounds(thing, ammo);
			}
		}
		return rounds;
	}

	private static int LoadedRounds(Thing gun, AmmoDef ammo)
	{
		CompAmmoUser comp = gun?.TryGetComp<CompAmmoUser>();
		return comp != null && comp.UseAmmo && comp.CurrentAmmo == ammo ? comp.CurMagCount : 0;
	}

	private static int Fit(Pawn pawn, Thing thing, int wanted)
	{
		CompInventory inventory = pawn.TryGetComp<CompInventory>();
		if (inventory == null)
		{
			return wanted;
		}
		return inventory.CanFitInInventory(thing, out int count) ? Math.Min(wanted, count) : 0;
	}
}
