namespace NetWorthTracker.Data.Tests.TestHelpers;

internal sealed class TemporaryDatabasePaths : IAppPaths, IDisposable
{
    private readonly DirectoryInfo _directory = Directory.CreateTempSubdirectory("networth-tests-");

    public string DatabaseFilePath => $"{Path.Combine(_directory.FullName, "networth.db")};Pooling=False";

    public void Dispose()
    {
        _directory.Delete(true);
    }
}
