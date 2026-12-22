using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Apg.Generation;

/// <summary>
/// Записывает креды администратора в хранилище user-secrets — то же, что делает
/// <c>dotnet user-secrets set</c>, но без лишнего процесса и без пароля в списке аргументов.
/// </summary>
public static class UserSecretsWriter
{
    public static string GetSecretsPath(string userSecretsId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userSecretsId);

        var root = OperatingSystem.IsWindows()
            ? Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "Microsoft",
                "UserSecrets")
            : Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                ".microsoft",
                "usersecrets");

        return Path.Combine(root, userSecretsId, "secrets.json");
    }

    public static string Write(
        string userSecretsId,
        string email,
        string userName,
        string password)
    {
        var path = GetSecretsPath(userSecretsId);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);

        var node = ReadExisting(path);
        node["App:SeedAdmin:Email"] = email;
        node["App:SeedAdmin:UserName"] = userName;
        node["App:SeedAdmin:Password"] = password;

        var json = node.ToJsonString(new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(path, json + Environment.NewLine, new UTF8Encoding(false));
        return path;
    }

    private static JsonObject ReadExisting(string path)
    {
        if (!File.Exists(path))
        {
            return new JsonObject();
        }

        try
        {
            return JsonNode.Parse(File.ReadAllText(path)) as JsonObject ?? new JsonObject();
        }
        catch (JsonException)
        {
            // Битый secrets.json не должен блокировать генерацию: перезаписываем.
            return new JsonObject();
        }
    }
}
