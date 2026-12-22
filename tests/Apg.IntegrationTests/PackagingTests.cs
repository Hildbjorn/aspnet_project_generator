using Apg.IntegrationTests.Support;

namespace Apg.IntegrationTests;

/// <summary>
/// Сквозной сценарий фазы 6: пакет собирается, ставится как локальный tool
/// и самопроверка внутри установленного <c>apg</c> проходит.
/// </summary>
[Collection("Generated projects")]
public class PackagingTests
{
    [Fact]
    public async Task Package_installs_as_tool_and_self_test_passes()
    {
        using var temp = new TempDirectory();
        var repo = ToolRunner.FindRepoRoot();
        var artifacts = Path.Combine(temp.Path, "artifacts");

        var pack = await ToolRunner.RunDotnetAsync(
            repo,
            ["pack", Path.Combine("src", "Apg"), "-c", "Release", "-o", artifacts, "--nologo"],
            TimeSpan.FromMinutes(5));

        Assert.True(
            pack.Code == 0,
            $"dotnet pack вернул {pack.Code}.{Environment.NewLine}stdout: {pack.StdOut}{Environment.NewLine}stderr: {pack.StdErr}");

        var packages = Directory.GetFiles(artifacts, "Apg.Tool.*.nupkg");
        Assert.Single(packages);

        var tools = Path.Combine(temp.Path, "tools");
        var install = await ToolRunner.RunDotnetAsync(
            repo,
            [
                "tool", "install",
                "--tool-path", tools,
                "--add-source", artifacts,
                "--ignore-failed-sources",
                "Apg.Tool",
            ],
            TimeSpan.FromMinutes(5));

        Assert.True(
            install.Code == 0,
            $"dotnet tool install вернул {install.Code}.{Environment.NewLine}stdout: {install.StdOut}{Environment.NewLine}stderr: {install.StdErr}");

        var executable = Path.Combine(tools, OperatingSystem.IsWindows() ? "apg.exe" : "apg");
        Assert.True(File.Exists(executable), "установленный tool не содержит apg");

        var version = await ToolRunner.RunProcessAsync(
            executable,
            ["--version"],
            temp.Path,
            TimeSpan.FromSeconds(60));

        Assert.True(version.Code == 0, $"apg --version вернул {version.Code}: {version.StdErr}");
        Assert.Contains("0.1.0", version.StdOut);

        var selfTest = await ToolRunner.RunProcessAsync(
            executable,
            ["--self-test"],
            temp.Path,
            TimeSpan.FromMinutes(2));

        Assert.True(
            selfTest.Code == 0,
            $"apg --self-test вернул {selfTest.Code}.{Environment.NewLine}stdout: {selfTest.StdOut}{Environment.NewLine}stderr: {selfTest.StdErr}");
        Assert.Contains("OK", selfTest.StdOut);

        // Самопроверка не должна оставлять файлов в рабочем каталоге.
        Assert.DoesNotContain(
            Directory.GetFileSystemEntries(temp.Path, "*", SearchOption.TopDirectoryOnly),
            path => Path.GetFileName(path) is not ("artifacts" or "tools"));
    }
}
