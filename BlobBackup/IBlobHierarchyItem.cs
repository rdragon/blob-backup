namespace BlobBackup;

public interface IBlobHierarchyItem
{
    /// <summary>
    /// The full name of the blob, including the folder that was used to list the blobs.
    /// Uses '/' as the path delimiter.
    /// </summary>
    string BlobName { get; }

    /// <summary>
    /// The size of the blob in bytes.
    /// </summary>
    long Length { get; }

    /// <summary>
    /// The access tier of the blob, e.g. "Archive" or "Hot". Null if unknown.
    /// </summary>
    string? AccessTier { get; }
}
