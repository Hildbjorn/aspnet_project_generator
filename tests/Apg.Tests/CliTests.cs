using Apg.Cli;

namespace Apg.Tests;

public class CliTests
{
    private static (int Code, string StdOut, string StdErr) Run(params string[] args)
    {
        var output = new StringWriter();
        var error = new StringWriter();

        var code = ApgApp.Run(args, output, error);

        return (code, output.ToString(), error.ToString());
    }

    [Fact]
    public void Version_prints_tool_version()
    {
        var result = Run("--version");

        Assert.Equal(ExitCodes.Ok, result.Code);
        Assert.StartsWith("apg ", result.StdOut);
        Assert.Empty(result.StdErr);
    }

    [Fact]
    public void No_arguments_without_console_prints_help()
    {
        var result = Run();

        Assert.Equal(ExitCodes.Ok, result.Code);
        Assert.Contains("--help", result.StdOut);
    }

    [Theory]
    [InlineData("-h")]
    [InlineData("--help")]
    public void Help_prints_usage(string flag)
    {
        var result = Run(flag);

        Assert.Equal(ExitCodes.Ok, result.Code);
        Assert.Contains("Использование:", result.StdOut);
    }

    [Fact]
    public void Unknown_argument_returns_usage_exit_code()
    {
        var result = Run("--nope");

        Assert.Equal(ExitCodes.Usage, result.Code);
        Assert.Contains("--nope", result.StdErr);
        Assert.Empty(result.StdOut);
    }

    [Fact]
    public void Dry_run_succeeds_without_writing()
    {
        var result = Run("--dry-run", "--name", "MyShop", "--no-admin");

        Assert.Equal(ExitCodes.Ok, result.Code);
        Assert.Contains("Проект:", result.StdOut);
        Assert.Contains("--dry-run", result.StdOut);
    }

    [Fact]
    public void Dry_run_reports_resolution_errors()
    {
        var result = Run("--dry-run", "--name", "Data", "--no-admin");

        Assert.Equal(ExitCodes.Usage, result.Code);
        Assert.Contains("зарезервировано", result.StdErr);
    }

    [Fact]
    public void Self_test_passes()
    {
        var result = Run("--self-test");

        Assert.Equal(ExitCodes.Ok, result.Code);
        Assert.Contains("OK", result.StdOut);
    }

    [Fact]
    public void Plain_and_verbose_are_accepted()
    {
        var result = Run("--dry-run", "--plain", "--verbose", "--name", "MyShop", "--no-admin");

        Assert.Equal(ExitCodes.Ok, result.Code);
        Assert.Empty(result.StdErr);
    }
}
