using System;
using System.Collections.Generic;
using System.Linq;
using CombatExtended;
using RimWorld;
using Verse;
using CELoadout = CombatExtended.Loadout;
using CESlot = CombatExtended.LoadoutSlot;

namespace BambaLoadout.CECompat;

/// <summary>
/// Mirrors each pawn's BambaLoadout (primary, secondary, support item, ammo) into its assigned CE loadout, one way.
/// A CE loadout shared by several pawns gets the largest count any of them wants. Slots the mirror created are its own:
/// it sets their count and removes them when no longer wanted. A slot the player made is never lowered or removed, only
/// raised when the loadout wants more (else CE would drop what this mod fetches). A pawn on CE's default loadout with
/// a weapon or support preference gets a new CE loadout (CE never drops anything under the default, so others need none).
/// </summary>
public class CEMirror : GameComponent
{
	private const int Interval = 250;

	private List<MirrorRecord> records = new List<MirrorRecord>();

	public CEMirror(Game game)
	{
	}

	public override void GameComponentTick()
	{
		if (Find.TickManager.TicksGame % Interval == 0)
		{
			Sync();
		}
	}

	public void Sync()
	{
		if (LoadoutManager.Loadouts == null)
		{
			return;
		}
		// A deleted loadout's records go; matching by reference, so a new loadout that reuses the id is not mistaken for it.
		records.RemoveAll(r => r.loadout == null || !LoadoutManager.Loadouts.Contains(r.loadout));

		Dictionary<CELoadout, Dictionary<ThingDef, int>> wanted = new Dictionary<CELoadout, Dictionary<ThingDef, int>>();
		foreach (Pawn pawn in Candidates())
		{
			Loadout bamba = CompBambaLoadout.Of(pawn)?.Loadout;
			if (bamba == null)
			{
				continue;
			}
			CELoadout target = pawn.GetLoadout();
			if (target.defaultLoadout)
			{
				if (bamba.primary == null && bamba.secondary == null && bamba.support == null)
				{
					continue;
				}
				target = NewLoadoutFor(pawn);
			}
			if (!wanted.TryGetValue(target, out Dictionary<ThingDef, int> merged))
			{
				wanted[target] = merged = new Dictionary<ThingDef, int>();
			}
			foreach (KeyValuePair<ThingDef, int> want in Wants(pawn, bamba))
			{
				merged[want.Key] = Math.Max(merged.GetValueOrDefault(want.Key), want.Value);
			}
		}
		// Loadouts written before that nobody wants anything from now: take the mirrored slots out.
		foreach (CELoadout loadout in records.Select(r => r.loadout).Distinct().ToList())
		{
			if (!wanted.ContainsKey(loadout))
			{
				wanted[loadout] = new Dictionary<ThingDef, int>();
			}
		}
		foreach (KeyValuePair<CELoadout, Dictionary<ThingDef, int>> pair in wanted)
		{
			Apply(pair.Key, pair.Value);
		}
	}

	/// <summary>Player colonists on a map plus every pawn CE has a loadout for (that includes caravans).</summary>
	private static IEnumerable<Pawn> Candidates()
	{
		HashSet<Pawn> pawns = new HashSet<Pawn>(PawnsFinder.AllMaps_FreeColonists);
		pawns.UnionWith(LoadoutManager.AssignedLoadouts.Keys);
		return pawns.Where(p => !p.Dead && !p.Destroyed && p.RaceProps.Humanlike && p.Faction == Faction.OfPlayerSilentFail).ToList();
	}

	private static Dictionary<ThingDef, int> Wants(Pawn pawn, Loadout bamba)
	{
		Dictionary<ThingDef, int> wants = new Dictionary<ThingDef, int>();
		void Add(ThingDef def, int count)
		{
			if (def != null && count > 0)
			{
				wants[def] = wants.GetValueOrDefault(def) + count;
			}
		}
		Add(bamba.primary, 1);
		Add(bamba.secondary, 1);
		Add(bamba.support, bamba.supportCount);
		if (CECompat.AmmoWant(pawn, bamba, out AmmoDef ammo, out int rounds, out int loaded))
		{
			Add(ammo, CECompat.WantedRounds(bamba, rounds, loaded));
		}
		return wants;
	}

	private void Apply(CELoadout loadout, Dictionary<ThingDef, int> wants)
	{
		HashSet<ThingDef> mine = new HashSet<ThingDef>(records.Where(r => r.loadout == loadout).Select(r => r.def));
		foreach (ThingDef def in mine.Where(d => !wants.ContainsKey(d)))
		{
			CESlot slot = OwnSlot(loadout, def);
			if (slot != null)
			{
				loadout.RemoveSlot(slot);
			}
		}
		records.RemoveAll(r => r.loadout == loadout);
		foreach (KeyValuePair<ThingDef, int> want in wants)
		{
			CESlot slot = OwnSlot(loadout, want.Key);
			if (slot == null)
			{
				loadout.AddSlot(new CESlot(want.Key, want.Value));
				records.Add(new MirrorRecord(loadout, want.Key));
			}
			else if (mine.Contains(want.Key))
			{
				slot.count = want.Value;
				records.Add(new MirrorRecord(loadout, want.Key));
			}
			else if (slot.count < want.Value)
			{
				slot.count = want.Value;
			}
		}
	}

	private static CESlot OwnSlot(CELoadout loadout, ThingDef def)
	{
		return loadout.OwnSlots.FirstOrDefault(s => s.genericDef == null && s.thingDef == def);
	}

	/// <summary>
	/// Without CE's basic slots (medicine, meals, drugs), so it holds only what the BambaLoadout asks for; and without
	/// dropUndefined, so CE only drops surplus of what it lists and the pawn keeps everything else, as under the default.
	/// </summary>
	private static CELoadout NewLoadoutFor(Pawn pawn)
	{
		string head = (pawn.Name?.ToStringShort ?? pawn.LabelShort) + " " + "CE_DefaultLoadoutName".Translate();
		string label = head;
		for (int i = 2; LoadoutManager.Loadouts.Any(l => l.label == label); i++)
		{
			label = head + " " + i;
		}
		CELoadout loadout = new CELoadout(label) { dropUndefined = false };
		LoadoutManager.AddLoadout(loadout);
		pawn.SetLoadout(loadout);
		return loadout;
	}

	public override void ExposeData()
	{
		Scribe_Collections.Look(ref records, "records", LookMode.Deep);
		if (Scribe.mode == LoadSaveMode.PostLoadInit)
		{
			records ??= new List<MirrorRecord>();
			records.RemoveAll(r => r.def == null || r.loadout == null);
		}
	}
}

/// <summary>One slot the mirror created in a CE loadout.</summary>
public class MirrorRecord : IExposable
{
	public CELoadout loadout;
	public ThingDef def;

	public MirrorRecord()
	{
	}

	public MirrorRecord(CELoadout loadout, ThingDef def)
	{
		this.loadout = loadout;
		this.def = def;
	}

	public void ExposeData()
	{
		Scribe_References.Look(ref loadout, "loadout");
		Scribe_Defs.Look(ref def, "def");
	}
}
