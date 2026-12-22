using Apg.Model;

namespace Apg.Tests;

public class ProjectNameTests
{
    [Theory]
    [InlineData("Мой магазин", "MoyMagazin")]
    [InlineData("мой-магазин", "MoyMagazin")]
    [InlineData("my-shop", "MyShop")]
    [InlineData("my_shop", "MyShop")]
    [InlineData("myShop", "MyShop")]
    [InlineData("123shop", "App123shop")]
    [InlineData("Щука", "Shchuka")]
    [InlineData("!!!", "")]
    public void Normalize_produces_pascal_case_identifier(string raw, string expected) =>
        Assert.Equal(expected, ProjectName.Normalize(raw));

    [Theory]
    [InlineData("MyShop", "My Shop")]
    [InlineData("MoyMagazin", "Moy Magazin")]
    [InlineData("XMLParser", "XML Parser")]
    [InlineData("Shop", "Shop")]
    public void Site_name_splits_words(string name, string expected) =>
        Assert.Equal(expected, ProjectName.ToSiteName(name));

    [Theory]
    [InlineData("MyShop")]
    [InlineData("_shop")]
    [InlineData("Shop2Go")]
    public void Valid_identifiers_pass(string name) =>
        Assert.Null(ProjectName.Validate(name));

    [Theory]
    [InlineData("")]
    [InlineData("My-Shop")]
    [InlineData("1Shop")]
    [InlineData("Мой")]
    [InlineData("class")]
    [InlineData("Data")]
    [InlineData("data")]
    [InlineData("wwwroot")]
    public void Invalid_identifiers_fail(string name) =>
        Assert.NotNull(ProjectName.Validate(name));

    [Fact]
    public void Create_builds_site_name()
    {
        var project = ProjectName.Create("MyShop");

        Assert.Equal("MyShop", project.Name);
        Assert.Equal("My Shop", project.SiteName);
    }

    [Fact]
    public void Create_rejects_invalid_name() =>
        Assert.Throws<ArgumentException>(() => ProjectName.Create("My-Shop"));

    [Fact]
    public void TryFromDirectoryName_transliterates()
    {
        var ok = ProjectName.TryFromDirectoryName("Мой магазин", out var project, out var error);

        Assert.True(ok);
        Assert.Null(error);
        Assert.NotNull(project);
        Assert.Equal("MoyMagazin", project.Name);
        Assert.Equal("Moy Magazin", project.SiteName);
    }

    [Fact]
    public void TryFromDirectoryName_fails_for_empty()
    {
        var ok = ProjectName.TryFromDirectoryName("!!!", out var project, out var error);

        Assert.False(ok);
        Assert.Null(project);
        Assert.Contains("--name", error);
    }
}
