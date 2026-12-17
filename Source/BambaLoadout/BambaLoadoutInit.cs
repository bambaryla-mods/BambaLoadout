using HarmonyLib;
using Verse;

namespace BambaLoadout;

[StaticConstructorOnStartup]
public static class BambaLoadoutInit
{
	static BambaLoadoutInit()
	{
		new Harmony("bambaryla.bambaloadout").PatchAll();
	}
}
