using System.Text.Json;

using Apg.Generation;

namespace Apg.Tests;

public class UserSecretsWriterTests : IDisposable
{
    private readonly string _id = "apg-test-" + Guid.NewGuid().ToString("N");
    private readonly string _path;

    public UserSecretsWriterTests()
    {
        _path = UserSecretsWriter.GetSecretsPath(_id);
    }

    [Fact]
    public void Writes_secrets_into_user_secrets_store()
    {
        var written = UserSecretsWriter.Write(_id, "admin@example.com", "admin", "Adm1n!Pass");

        Assert.Equal(_path, written);
        Assert.True(File.Exists(_path));

        using var document = JsonDocument.Parse(File.ReadAllText(_path));
        Assert.Equal("admin@example.com", document.RootElement.GetProperty("App:SeedAdmin:Email").GetString());
        Assert.Equal("admin", document.RootElement.GetProperty("App:SeedAdmin:UserName").GetString());
        Assert.Equal("Adm1n!Pass", document.RootElement.GetProperty("App:SeedAdmin:Password").GetString());
    }

    [Fact]
    public void Keeps_other_keys_and_repairs_broken_file()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
        File.WriteAllText(_path, """{ "Some:Other": "value" }""");

        UserSecretsWriter.Write(_id, "a@example.com", "a", "Adm1n!Pass");

        using (var document = JsonDocument.Parse(File.ReadAllText(_path)))
        {
            Assert.Equal("value", document.RootElement.GetProperty("Some:Other").GetString());
        }

        File.WriteAllText(_path, "{ broken");
        UserSecretsWriter.Write(_id, "b@example.com", "b", "Adm1n!Pass");

        using var repaired = JsonDocument.Parse(File.ReadAllText(_path));
        Assert.Equal("b@example.com", repaired.RootElement.GetProperty("App:SeedAdmin:Email").GetString());
    }

    public void Dispose()
    {
        var directory = Path.GetDirectoryName(_path)!;
        if (Directory.Exists(directory))
        {
            Directory.Delete(directory, recursive: true);
        }
    }
}
