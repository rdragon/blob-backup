namespace BlobBackup;

public class DriveBlobContainerClient : IBlobContainerClient
{
    private readonly string _path;

    public DriveBlobContainerClient(string path) => _path = path.Replace('/', Path.DirectorySeparatorChar);

    public async Task CreateIfNotExists()
    {
        await Task.CompletedTask;
        Directory.CreateDirectory(_path);
    }

    public IBlobClient GetBlobClient(string blobName)
    {
        return new DriveBlobClient(Path.Combine(_path, blobName.Replace('/', Path.DirectorySeparatorChar)));
    }

    /// <summary>
    /// Returns all files inside the given folder (recursively). Like the Azure implementation, the returned blob names consist
    /// of the given folder followed by the path of the file relative to that folder, using '/' as the path delimiter.
    /// </summary>
    public async IAsyncEnumerable<IBlobHierarchyItem> GetBlobsByHierarchy(string folder)
    {
        await Task.CompletedTask;

        var folderPath = Path.Combine(_path, folder.Replace('/', Path.DirectorySeparatorChar));

        if (Directory.Exists(folderPath))
        {
            foreach (var path in Directory.GetFiles(folderPath, "*", SearchOption.AllDirectories))
            {
                var relativePath = Path.GetRelativePath(folderPath, path).Replace(Path.DirectorySeparatorChar, '/');

                yield return new DriveBlobHierarchyItem($"{folder}/{relativePath}", new FileInfo(path).Length);
            }
        }
    }
}
