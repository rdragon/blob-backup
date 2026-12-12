namespace BlobBackup;

public record DriveBlobHierarchyItem(string BlobName, long Length) : IBlobHierarchyItem
{
    // Same value as in DriveBlobProperties: files on the file system are always considered to be 'hot'.
    public string? AccessTier => "Hot";
}
