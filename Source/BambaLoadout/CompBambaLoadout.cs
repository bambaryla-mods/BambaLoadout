using Verse;

namespace BambaLoadout;

public class CompProperties_BambaLoadout : CompProperties
{
	public CompProperties_BambaLoadout()
	{
		compClass = typeof(CompBambaLoadout);
	}
}

/// <summary>Holds a pawn's loadout. Present on every pawn (added to BasePawn), used only by player humanlikes.</summary>
public class CompBambaLoadout : ThingComp
{
	private Loadout loadout;

	public Loadout Loadout => loadout ??= new Loadout();

	public void SetLoadout(Loadout copy) => loadout = copy ?? new Loadout();

	public Pawn Pawn => parent as Pawn;

	public static CompBambaLoadout Of(Pawn pawn) => pawn?.GetComp<CompBambaLoadout>();

	public override void PostExposeData()
	{
		base.PostExposeData();
		Scribe_Deep.Look(ref loadout, "bambaLoadout");
	}
}
