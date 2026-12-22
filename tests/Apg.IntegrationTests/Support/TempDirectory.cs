namespace Apg.IntegrationTests.Support;

internal sealed class TempDirectory : IDisposable
{
    private readonly string _root;

    public TempDirectory()
    {
        _root = System.IO.Path.Combine(
            System.IO.Path.GetTempPath(),
            "apg-integration",
            Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_root);
    }

    public string Path => _root;

    public void Dispose()
    {
        try
        {
            Directory.Delete(_root, recursive: true);
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
}
