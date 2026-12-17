using System;
using Verse;

namespace BambaLoadout;

/// <summary>
/// Hooks for an inventory mod (the Combat Extended compat sets them). The defaults do nothing, so without one the
/// pawn carries anything it is asked to.
/// </summary>
public static class LoadoutInventory
{
	/// <summary>How many of this thing the pawn can still carry, at most the wanted count.</summary>
	public static Func<Pawn, Thing, int, int> Fit = (pawn, thing, wanted) => wanted;

	/// <summary>Called after the player edits a pawn's loadout in the tab.</summary>
	public static Action<Pawn> Changed = pawn => { };
}
