namespace BambaLoadout;

public enum SlotStatus
{
	None,
	Wearing,
	NoneAvailable,
	NotAllowed,
}

/// <summary>Loadout logic that needs no game state: the apparel score bonus and the per-slot status word.</summary>
public static class LoadoutRules
{
	/// <summary>Added to the vanilla apparel score when the apparel is one of the pawn's loadout preferences.</summary>
	public const float PreferenceBonus = 100f;

	public static float ApparelScoreBonus(bool isPreferred)
	{
		return isPreferred ? PreferenceBonus : 0f;
	}

	/// <summary>Blank without a preference; Wearing; else NotAllowed beats NoneAvailable; available but not worn yet is blank.</summary>
	public static SlotStatus StatusOf(bool hasPreference, bool wearingPreferred, bool policyAllows, bool anyAvailable)
	{
		if (!hasPreference)
		{
			return SlotStatus.None;
		}
		if (wearingPreferred)
		{
			return SlotStatus.Wearing;
		}
		if (!policyAllows)
		{
			return SlotStatus.NotAllowed;
		}
		return anyAvailable ? SlotStatus.None : SlotStatus.NoneAvailable;
	}
}
