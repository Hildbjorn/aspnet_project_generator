using Apg.Model;

namespace Apg.Tests;

public class PresetTests
{
    [Fact]
    public void Default_preset_is_standard() => Assert.Equal(Preset.Standard, Presets.Default);

    [Fact]
    public void Plain_has_no_features() => Assert.Empty(Presets.FeaturesOf(Preset.Plain));

    [Fact]
    public void Minimal_has_no_features() => Assert.Empty(Presets.FeaturesOf(Preset.Minimal));

    [Fact]
    public void Standard_has_api() =>
        Assert.Equal([Feature.Api], Presets.FeaturesOf(Preset.Standard).Order());

    [Fact]
    public void Chartjs_has_api_and_chartjs() =>
        Assert.Equal(
            [Feature.Api, Feature.Chartjs],
            Presets.FeaturesOf(Preset.Chartjs).Order());

    [Fact]
    public void Full_has_all_features() =>
        Assert.Equal(Features.Order, Presets.FeaturesOf(Preset.Full).Order());

    [Theory]
    [InlineData("plain", Preset.Plain)]
    [InlineData("STANDARD", Preset.Standard)]
    [InlineData("full", Preset.Full)]
    public void TryParse_preset(string value, Preset expected)
    {
        Assert.True(Presets.TryParse(value, out var preset));
        Assert.Equal(expected, preset);
    }

    [Fact]
    public void TryParse_unknown_preset_fails() =>
        Assert.False(Presets.TryParse("slim", out _));

    [Fact]
    public void Features_are_joined_in_defined_order() =>
        Assert.Equal(
            "api, chartjs, tests, format",
            Features.JoinIds(new[] { Feature.Format, Feature.Api, Feature.Tests, Feature.Chartjs }));
}

public class FrameworkTests
{
    [Theory]
    [InlineData("10", FrameworkChoice.Net10)]
    [InlineData("net11.0", FrameworkChoice.Net11)]
    [InlineData("8", FrameworkChoice.Net8)]
    public void TryParse_framework(string value, FrameworkChoice expected)
    {
        Assert.True(Frameworks.TryParse(value, out var framework));
        Assert.Equal(expected, framework);
    }

    [Theory]
    [InlineData("7")]
    [InlineData("net")]
    [InlineData("abc")]
    public void TryParse_unknown_framework_fails(string value) =>
        Assert.False(Frameworks.TryParse(value, out _));

    [Fact]
    public void Tfm_is_derived_from_major() =>
        Assert.Equal("net10.0", FrameworkChoice.Net10.Tfm());

    [Theory]
    [InlineData(FrameworkChoice.Net8, true)]
    [InlineData(FrameworkChoice.Net9, true)]
    [InlineData(FrameworkChoice.Net10, false)]
    [InlineData(FrameworkChoice.Net11, false)]
    public void Legacy_detection(FrameworkChoice framework, bool legacy) =>
        Assert.Equal(legacy, framework.IsLegacy());
}

public class AuthModeTests
{
    [Fact]
    public void Default_auth_is_custom() => Assert.Equal(AuthMode.Custom, AuthModes.Default);

    [Theory]
    [InlineData("identity", AuthMode.Identity)]
    [InlineData("CUSTOM", AuthMode.Custom)]
    public void TryParse_auth(string value, AuthMode expected)
    {
        Assert.True(AuthModes.TryParse(value, out var mode));
        Assert.Equal(expected, mode);
    }

    [Fact]
    public void TryParse_unknown_auth_fails() =>
        Assert.False(AuthModes.TryParse("jwt", out _));
}
