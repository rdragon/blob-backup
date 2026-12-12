namespace BlobBackup;

/// <summary>
/// Creates an overview of the files (blobs) in the blob storage folder.
/// </summary>
public class StatsProvider
{
    private readonly BlobProvider _blobProvider;
    private readonly BlobProviderSettings _settings;

    public StatsProvider(BlobProvider blobProvider, BlobProviderSettings settings)
    {
        _settings = settings;
        _blobProvider = blobProvider;
    }

    /// <summary>
    /// Lists all blobs in the blob storage folder. Nothing is downloaded, so the cipher key is not needed.
    /// </summary>
    public async Task<BlobStats> GetStats()
    {
        var items = new List<IBlobHierarchyItem>();

        await foreach (var item in _blobProvider.GetBlobs())
        {
            items.Add(item);
        }

        return BlobStats.Create(_settings.BlobStorageFolder, items);
    }
}
