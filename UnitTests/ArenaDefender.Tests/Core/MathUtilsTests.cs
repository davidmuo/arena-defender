using ArenaDefender.Core;

namespace ArenaDefender.Tests.Core;

/// <summary>Tests the scalar helpers used for clamping, interpolation and range mapping.</summary>
public class MathUtilsTests
{
    [Theory]
    [InlineData(5, 0, 10, 5)]
    [InlineData(-3, 0, 10, 0)]
    [InlineData(42, 0, 10, 10)]
    public void Clamp_KeepsValueInRange(float value, float min, float max, float expected) =>
        Approx.Equal(expected, MathUtils.Clamp(value, min, max));

    [Theory]
    [InlineData(0, 10, 0f, 0)]
    [InlineData(0, 10, 0.5f, 5)]
    [InlineData(0, 10, 1f, 10)]
    public void Lerp_InterpolatesLinearly(float a, float b, float t, float expected) =>
        Approx.Equal(expected, MathUtils.Lerp(a, b, t));

    [Fact]
    public void Remap_MapsBetweenRanges() =>
        Approx.Equal(50f, MathUtils.Remap(5f, 0f, 10f, 0f, 100f));

    [Fact]
    public void Remap_ClampsOutOfRangeInputs()
    {
        Approx.Equal(100f, MathUtils.Remap(15f, 0f, 10f, 0f, 100f));
        Approx.Equal(0f, MathUtils.Remap(-5f, 0f, 10f, 0f, 100f));
    }

    [Fact]
    public void SmoothTowards_MovesTowardTargetWithoutOvershooting()
    {
        float step = MathUtils.SmoothTowards(0f, 10f, 0.5f, 1f / 60f);
        Assert.True(step > 0f && step < 10f, $"Expected progress within (0,10) but got {step}.");
    }

    [Fact]
    public void SmoothTowards_ConvergesOverManySteps()
    {
        float value = 0f;
        for (int i = 0; i < 600; i++)
            value = MathUtils.SmoothTowards(value, 10f, 0.3f, 1f / 60f);
        Approx.Equal(10f, value, 0.05f);
    }
}
