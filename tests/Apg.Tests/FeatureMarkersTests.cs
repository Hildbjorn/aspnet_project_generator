using Apg.Generation;

namespace Apg.Tests;

public class FeatureMarkersTests
{
    private static readonly IReadOnlySet<string> ApiOnly =
        new HashSet<string>(StringComparer.Ordinal) { "api" };

    [Fact]
    public void Keeps_enabled_block()
    {
        var text = """
            before
            // # feature:api
            kept
            // # /feature:api
            after
            """;

        var rendered = FeatureMarkers.Render("Program.cs", text, ApiOnly);

        Assert.Contains("kept", rendered);
        Assert.DoesNotContain("feature:", rendered);
        Assert.StartsWith("before", rendered);
        Assert.EndsWith("after", rendered);
    }

    [Fact]
    public void Removes_disabled_block()
    {
        var text = """
            before
            // # feature:tests
            removed
            // # /feature:tests
            after
            """;

        var rendered = FeatureMarkers.Render("Program.cs", text, ApiOnly);

        Assert.DoesNotContain("removed", rendered);
        Assert.DoesNotContain("feature:", rendered);
    }

    [Fact]
    public void Supports_nested_blocks()
    {
        var text = """
            // # feature:api
            api
            // # feature:chartjs
            chart
            // # /feature:chartjs
            // # /feature:api
            """;

        Assert.Contains("api", FeatureMarkers.Render("a.cs", text, ApiOnly));
        Assert.DoesNotContain("chart", FeatureMarkers.Render("a.cs", text, ApiOnly));

        var both = new HashSet<string>(StringComparer.Ordinal) { "api", "chartjs" };
        var rendered = FeatureMarkers.Render("a.cs", text, both);
        Assert.Contains("api", rendered);
        Assert.Contains("chart", rendered);
    }

    [Theory]
    [InlineData("Razor.cshtml", "<!-- # feature:api -->\nkeep\n<!-- # /feature:api -->\n")]
    [InlineData("README.md", "<!-- # feature:api -->\nkeep\n<!-- # /feature:api -->\n")]
    [InlineData("notes.txt", "# feature:api\nkeep\n# /feature:api\n")]
    [InlineData(".gitignore", "# feature:api\nkeep\n# /feature:api\n")]
    [InlineData("site.js", "// # feature:api\nkeep\n// # /feature:api\n")]
    [InlineData("site.scss", "// # feature:api\nkeep\n// # /feature:api\n")]
    public void Accepts_marker_syntax_per_file_type(string path, string text)
    {
        var rendered = FeatureMarkers.Render(path, text, ApiOnly);

        Assert.Contains("keep", rendered);
        Assert.DoesNotContain("feature:", rendered);
    }

    [Fact]
    public void Closing_without_opening_fails()
    {
        var text = "// # /feature:api\n";

        var exception = Assert.Throws<GenerationException>(
            () => FeatureMarkers.Render("Program.cs", text, ApiOnly));

        Assert.Contains("без открытия", exception.Message);
        Assert.Contains("Program.cs", exception.Message);
    }

    [Fact]
    public void Foreign_closing_fails()
    {
        var text = """
            // # feature:api
            // # /feature:tests
            """;

        var exception = Assert.Throws<GenerationException>(
            () => FeatureMarkers.Render("Program.cs", text, ApiOnly));

        Assert.Contains("ожидалось", exception.Message);
    }

    [Fact]
    public void Unknown_feature_fails()
    {
        var text = "// # feature:payments\n";

        var exception = Assert.Throws<GenerationException>(
            () => FeatureMarkers.Render("Program.cs", text, ApiOnly));

        Assert.Contains("неизвестная фича", exception.Message);
        Assert.Contains("payments", exception.Message);
    }

    [Fact]
    public void Unclosed_block_fails()
    {
        var text = "// # feature:api\nbody\n";

        var exception = Assert.Throws<GenerationException>(
            () => FeatureMarkers.Render("Program.cs", text, ApiOnly));

        Assert.Contains("не закрыт", exception.Message);
    }

    [Fact]
    public void Json_markers_fail()
    {
        var text = """
            {
              // # feature:api
              "api": true
            }
            """;

        var exception = Assert.Throws<GenerationException>(
            () => FeatureMarkers.Render("appsettings.json", text, ApiOnly));

        Assert.Contains("не поддерживают маркеры", exception.Message);
    }

    [Fact]
    public void Preserves_line_endings_as_lf()
    {
        var text = "a\r\nb\r\n";

        Assert.Equal("a\nb\n", FeatureMarkers.Render("a.cs", text, ApiOnly));
    }
}
