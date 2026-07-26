using ArenaDefender.Config;
using ArenaDefender.Systems;

namespace ArenaDefender.Tests.Systems;

/// <summary>
/// Verifies the ultimate's charge/spend rules: how the meter fills, that it cannot be
/// spent early or twice, and that it clears between runs.
/// </summary>
public class UltimateSystemTests
{
    [Fact]
    public void NewSystem_StartsEmptyAndNotReady()
    {
        var ultimate = new UltimateSystem();
        Approx.Equal(0f, ultimate.Charge);
        Assert.False(ultimate.IsReady);
        Assert.False(ultimate.IsActive);
    }

    [Fact]
    public void Update_AccruesPassiveChargeOverTime()
    {
        var ultimate = new UltimateSystem();
        ultimate.Update(2f);
        Approx.Equal(GameBalance.UltimateChargePerSecond * 2f, ultimate.Charge);
    }

    [Fact]
    public void RegisterKill_AddsKillCharge()
    {
        var ultimate = new UltimateSystem();
        ultimate.RegisterKill();
        ultimate.RegisterKill();
        Approx.Equal(GameBalance.UltimateChargePerKill * 2f, ultimate.Charge);
    }

    [Fact]
    public void AddCharge_IsClampedAtFull()
    {
        var ultimate = new UltimateSystem();
        ultimate.AddCharge(5f);           // far more than a full meter
        Approx.Equal(1f, ultimate.Charge);
        Assert.True(ultimate.IsReady);
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(-0.5f)]
    public void AddCharge_IgnoresNonPositiveAmounts(float amount)
    {
        var ultimate = new UltimateSystem();
        ultimate.AddCharge(0.4f);
        ultimate.AddCharge(amount);
        Approx.Equal(0.4f, ultimate.Charge);
    }

    [Fact]
    public void TryActivate_WhenNotReady_FailsAndKeepsCharge()
    {
        var ultimate = new UltimateSystem();
        ultimate.AddCharge(0.9f);

        Assert.False(ultimate.TryActivate());
        Approx.Equal(0.9f, ultimate.Charge);
        Assert.False(ultimate.IsActive);
    }

    [Fact]
    public void TryActivate_WhenReady_SpendsMeterAndStartsBlades()
    {
        var ultimate = new UltimateSystem();
        ultimate.AddCharge(1f);

        Assert.True(ultimate.TryActivate());
        Approx.Equal(0f, ultimate.Charge);
        Assert.True(ultimate.IsActive);
        Approx.Equal(GameBalance.UltimateDuration, ultimate.ActiveRemaining);
    }

    [Fact]
    public void TryActivate_WhileAlreadyActive_DoesNotStack()
    {
        var ultimate = new UltimateSystem();
        ultimate.AddCharge(1f);
        Assert.True(ultimate.TryActivate());

        // Refill the meter mid-ultimate: a second activation must still be refused, so
        // a mashed key cannot spawn a second ring of blades.
        ultimate.AddCharge(1f);
        Assert.False(ultimate.TryActivate());
        Approx.Equal(1f, ultimate.Charge);
    }

    [Fact]
    public void Update_CountsDownActiveUltimate_AndStopsAtZero()
    {
        var ultimate = new UltimateSystem();
        ultimate.AddCharge(1f);
        ultimate.TryActivate();

        ultimate.Update(GameBalance.UltimateDuration * 0.5f);
        Assert.True(ultimate.IsActive);

        ultimate.Update(GameBalance.UltimateDuration);   // overshoot the remaining time
        Assert.False(ultimate.IsActive);
        Approx.Equal(0f, ultimate.ActiveRemaining);
    }

    [Fact]
    public void Reset_ClearsChargeAndActiveState()
    {
        var ultimate = new UltimateSystem();
        ultimate.AddCharge(1f);
        ultimate.TryActivate();

        ultimate.Reset();

        Approx.Equal(0f, ultimate.Charge);
        Assert.False(ultimate.IsActive);
        Assert.False(ultimate.IsReady);
    }
}
