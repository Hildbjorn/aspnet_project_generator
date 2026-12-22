using Apg.Cli;
using Apg.Model;

namespace Apg.Tests;

public class ArgParserTests
{
    [Fact]
    public void Parses_all_scalar_flags()
    {
        var result = ArgParser.Parse(
        [
            "--target", "out",
            "--name", "MyShop",
            "--port", "8010",
            "--preset", "full",
            "--auth", "identity",
            "--framework", "11",
            "--admin-email", "admin@example.com",
            "--admin-username", "boss",
            "--no-admin",
            "--yes",
            "--no-global-json",
            "--no-run",
            "--no-browser",
            "--plain",
            "--verbose",
            "--dry-run",
        ]);

        Assert.Empty(result.Errors);
        Assert.True(result.DryRun);
        Assert.Equal("out", result.Options.Target);
        Assert.Equal("MyShop", result.Options.Name);
        Assert.Equal(8010, result.Options.Port);
        Assert.Equal(Preset.Full, result.Options.Preset);
        Assert.Equal(AuthMode.Identity, result.Options.Auth);
        Assert.Equal(FrameworkChoice.Net11, result.Options.Framework);
        Assert.Equal("admin@example.com", result.Options.AdminEmail);
        Assert.Equal("boss", result.Options.AdminUsername);
        Assert.True(result.Options.NoAdmin);
        Assert.True(result.Options.Yes);
        Assert.True(result.Options.NoGlobalJson);
        Assert.True(result.Options.NoRunServer);
        Assert.True(result.Options.NoBrowser);
        Assert.True(result.Options.PlainOutput);
        Assert.True(result.Options.Verbose);
    }

    [Fact]
    public void Supports_equals_form()
    {
        var result = ArgParser.Parse(["--name=Shop", "--port=9000", "--framework=net10.0"]);

        Assert.Empty(result.Errors);
        Assert.Equal("Shop", result.Options.Name);
        Assert.Equal(9000, result.Options.Port);
        Assert.Equal(FrameworkChoice.Net10, result.Options.Framework);
    }

    [Fact]
    public void Records_feature_overrides()
    {
        var result = ArgParser.Parse(["--no-api", "--tests"]);

        Assert.Empty(result.Errors);
        Assert.False(result.Options.FeatureOverrides[Feature.Api]);
        Assert.True(result.Options.FeatureOverrides[Feature.Tests]);
    }

    [Fact]
    public void Unknown_flag_is_an_error()
    {
        var result = ArgParser.Parse(["--nope"]);

        Assert.Contains(result.Errors, e => e.Contains("--nope"));
    }

    [Fact]
    public void Missing_value_is_an_error()
    {
        var result = ArgParser.Parse(["--name"]);

        Assert.Contains(result.Errors, e => e.Contains("требует значения"));
    }

    [Theory]
    [InlineData("0")]
    [InlineData("65536")]
    [InlineData("abc")]
    public void Invalid_port_is_an_error(string value)
    {
        var result = ArgParser.Parse(["--port", value]);

        Assert.Contains(result.Errors, e => e.Contains("Некорректный порт"));
    }

    [Fact]
    public void Invalid_preset_is_an_error()
    {
        var result = ArgParser.Parse(["--preset", "slim"]);

        Assert.Contains(result.Errors, e => e.Contains("Неизвестный пресет"));
    }

    [Fact]
    public void Invalid_auth_is_an_error()
    {
        var result = ArgParser.Parse(["--auth", "jwt"]);

        Assert.Contains(result.Errors, e => e.Contains("Неизвестный режим авторизации"));
    }

    [Fact]
    public void Invalid_framework_is_an_error()
    {
        var result = ArgParser.Parse(["--framework", "7"]);

        Assert.Contains(result.Errors, e => e.Contains("Неизвестный TFM"));
    }

    [Fact]
    public void Conflicting_feature_flags_are_an_error()
    {
        var result = ArgParser.Parse(["--api", "--no-api"]);

        Assert.Contains(result.Errors, e => e.Contains("взаимоисключающие"));
    }

    [Fact]
    public void Help_and_version_flags_are_detected()
    {
        Assert.True(ArgParser.Parse(["-h"]).ShowHelp);
        Assert.True(ArgParser.Parse(["--help"]).ShowHelp);
        Assert.True(ArgParser.Parse(["--version"]).ShowVersion);
        Assert.True(ArgParser.Parse(["--self-test"]).ShowSelfTest);
    }

    [Fact]
    public void Short_verbose_flag_is_supported()
    {
        var result = ArgParser.Parse(["-v"]);

        Assert.Empty(result.Errors);
        Assert.True(result.Options.Verbose);
    }
}
