namespace Apg.Tests.Support;

internal sealed class TempDirectory : IDisposable
{
    private readonly string _root;

    public TempDirectory(string leaf = "MyShop")
    {
        _root = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "apg-tests", Guid.NewGuid().ToString("N"));
        Path = System.IO.Path.Combine(_root, leaf);
        Directory.CreateDirectory(Path);
    }

    public string Path { get; }

    public void Dispose()
    {
        try
        {
            Directory.Delete(_root, recursive: true);
        }
        catch (IOException)
        {
            // Тестовый мусор в temp не должен ломать прогон.
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
}
