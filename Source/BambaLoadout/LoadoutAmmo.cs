using System;
using Verse;

namespace BambaLoadout;

/// <summary>What an ammo mod reports about the rounds for a pawn's held weapon.</summary>
public class AmmoInfo
{
	public ThingDef def;
	public int carried;
	public int magazineSize;
}

/// <summary>
/// Hook for an ammo mod. While Source is null the tab has no Ammo box. When set, the tab shows the box and the
/// magazines dropdown (stored in Loadout.ammoMagazines); the ammo mod reads that count for its own restocking.
/// Source returns null when the pawn's weapon takes no ammo.
/// </summary>
public static class LoadoutAmmo
{
	public static Func<Pawn, AmmoInfo> Source;
}
