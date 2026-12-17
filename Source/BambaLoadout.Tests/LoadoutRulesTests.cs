using BambaLoadout;
using Xunit;

namespace BambaLoadout.Tests;

public class LoadoutRulesTests
{
	[Fact]
	public void Bonus_when_preferred()
	{
		Assert.Equal(100f, LoadoutRules.ApparelScoreBonus(true));
	}

	[Fact]
	public void Bonus_otherwise_zero()
	{
		Assert.Equal(0f, LoadoutRules.ApparelScoreBonus(false));
	}

	[Fact]
	public void Status_wearing()
	{
		Assert.Equal(SlotStatus.Wearing, LoadoutRules.StatusOf(true, true, true, true));
	}

	[Fact]
	public void Status_not_allowed_beats_none_available()
	{
		Assert.Equal(SlotStatus.NotAllowed, LoadoutRules.StatusOf(true, false, false, false));
	}

	[Fact]
	public void Status_none_available()
	{
		Assert.Equal(SlotStatus.NoneAvailable, LoadoutRules.StatusOf(true, false, true, false));
	}

	[Fact]
	public void Status_available_not_worn_yet_is_none()
	{
		Assert.Equal(SlotStatus.None, LoadoutRules.StatusOf(true, false, true, true));
	}

	[Fact]
	public void Status_blank_without_preference()
	{
		Assert.Equal(SlotStatus.None, LoadoutRules.StatusOf(false, false, true, true));
	}
}
