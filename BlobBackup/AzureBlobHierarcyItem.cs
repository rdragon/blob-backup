using Azure.Storage.Blobs.Models;

namespace BlobBackup;

public class AzureBlobHierarcyItem : IBlobHierarchyItem
{
    private readonly BlobHierarchyItem _blobHierarchyItem;

    public AzureBlobHierarcyItem(BlobHierarchyItem blobHierarchyItem)
    {
        _blobHierarchyItem = blobHierarchyItem;
    }

    public string BlobName => _blobHierarchyItem.Blob.Name;

    public long Length => _blobHierarchyItem.Blob.Properties.ContentLength ?? 0;

    public string? AccessTier => _blobHierarchyItem.Blob.Properties.AccessTier?.ToString();
}
