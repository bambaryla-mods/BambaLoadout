using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace BambaLoadout;

/// <summary>One apparel slot of the loadout: a layer plus the body part groups it covers.</summary>
public class LoadoutSlot
{
	public ApparelLayerDef layer;
	public List<BodyPartGroupDef> groups;
	public string label;
	/// <summary>Full name for generic slots (layer and body part); null for named slots.</summary>
	public string tooltip;
	public bool named;

	public string Id => layer.defName + "/" + groups[0].defName;

	public bool Fits(ThingDef apparel)
	{
		ApparelProperties props = apparel?.apparel;
		if (props == null || !props.layers.Contains(layer))
		{
			return false;
		}
		return props.bodyPartGroups.Any(g => groups.Contains(g));
	}

	public override string ToString() => label;
}
