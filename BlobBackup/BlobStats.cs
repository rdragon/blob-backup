using System.Globalization;
using System.Text;

namespace BlobBackup;

/// <summary>
/// Statistics about one kind of file (blob) in the blob storage, e.g. all shards.
/// </summary>
public record BlobKindStats(
    string Kind,
    int Count,
    long TotalBytes,
    long LargestBytes,
    IReadOnlyDictionary<string, int> AccessTierCounts)
{
    public long AverageBytes => Count == 0 ? 0 : TotalBytes / Count;
}

/// <summary>
/// An overview of all files (blobs) that are stored in the blob storage folder of a backup.
/// The files are grouped by kind, see the table in the README.
/// </summary>
public sealed class BlobStats
{
    /// <summary>
    /// The kind of all files that are not recognized.
    /// </summary>
    public const string OTHER_KIND = "other";

    /// <summary>
    /// The unknown access tier.
    /// </summary>
    public const string UNKNOWN_ACCESS_TIER = "unknown";

    private static readonly string[] _fileKinds = ["main-cipher-key", "index", "shards-changed"];

    private static readonly string[] _folderKinds = ["main-cipher-key-backups", "index-backups", "shard-tokens", "shards", "hot-shards"];

    /// <summary>
    /// All kinds in the order in which they are shown.
    /// </summary>
    public static IReadOnlyList<string> KindOrder { get; } =
        ["main-cipher-key", "main-cipher-key-backups", "index", "index-backups", "shard-tokens", "shards", "hot-shards", "shards-changed", OTHER_KIND];

    private BlobStats(string blobStorageFolder, IReadOnlyList<BlobKindStats> kinds)
    {
        BlobStorageFolder = blobStorageFolder;
        Kinds = kinds;
        Total = new BlobKindStats(
            Kind: "total",
            Count: kinds.Sum(kind => kind.Count),
            TotalBytes: kinds.Sum(kind => kind.TotalBytes),
            LargestBytes: kinds.Count == 0 ? 0 : kinds.Max(kind => kind.LargestBytes),
            AccessTierCounts: kinds
                .SelectMany(kind => kind.AccessTierCounts)
                .GroupBy(pair => pair.Key)
                .ToDictionary(group => group.Key, group => group.Sum(pair => pair.Value)));
    }

    public string BlobStorageFolder { get; }

    /// <summary>
    /// The statistics per kind. Only kinds for which at least one file exists are included.
    /// </summary>
    public IReadOnlyList<BlobKindStats> Kinds { get; }

    /// <summary>
    /// The statistics of all files together.
    /// </summary>
    public BlobKindStats Total { get; }

    /// <summary>
    /// Creates the stats of the given blobs. The names of the blobs must start with the blob storage folder.
    /// </summary>
    public static BlobStats Create(string blobStorageFolder, IEnumerable<IBlobHierarchyItem> items)
    {
        var itemsByKind = items.ToLookup(item => GetKind(blobStorageFolder, item.BlobName));
        var kindStats = new List<BlobKindStats>();

        foreach (var kind in KindOrder)
        {
            var kindItems = itemsByKind[kind].ToArray();

            if (kindItems.Length == 0)
            {
                continue;
            }

            kindStats.Add(new BlobKindStats(
                Kind: kind,
                Count: kindItems.Length,
                TotalBytes: kindItems.Sum(item => item.Length),
                LargestBytes: kindItems.Max(item => item.Length),
                AccessTierCounts: kindItems
                    .GroupBy(item => item.AccessTier ?? UNKNOWN_ACCESS_TIER)
                    .ToDictionary(group => group.Key, group => group.Count())));
        }

        return new BlobStats(blobStorageFolder, kindStats);
    }

    /// <summary>
    /// Returns the kind of the blob with the given name, e.g. "shards" for "my-backup/shards/0123".
    /// </summary>
    public static string GetKind(string blobStorageFolder, string blobName)
    {
        var prefix = blobStorageFolder + "/";
        var relativeName = blobName.StartsWith(prefix, StringComparison.Ordinal) ? blobName[prefix.Length..] : blobName;

        if (_fileKinds.Contains(relativeName))
        {
            return relativeName;
        }

        var slashIndex = relativeName.IndexOf('/');

        if (slashIndex > 0 && _folderKinds.Contains(relativeName[..slashIndex]))
        {
            return relativeName[..slashIndex];
        }

        return OTHER_KIND;
    }

    /// <summary>
    /// Returns a table with one line per kind, followed by a line with the totals.
    /// </summary>
    public string Format()
    {
        if (Total.Count == 0)
        {
            return $"No files found in blob storage folder '{BlobStorageFolder}'. " +
                "Check the container and the blob storage folder.";
        }

        var rows = new List<string[]> { new[] { "Kind", "Files", "Total size", "Average", "Largest", "Access tiers" } };
        rows.AddRange(Kinds.Select(GetRow));
        rows.Add(GetRow(Total));
        var widths = Enumerable.Range(0, rows[0].Length).Select(column => rows.Max(row => row[column].Length)).ToArray();
        var builder = new StringBuilder();
        builder.AppendLine($"Files in blob storage folder '{BlobStorageFolder}':");
        builder.AppendLine();

        for (var i = 0; i < rows.Count; i++)
        {
            if (i == rows.Count - 1)
            {
                // A separator line above the totals.
                builder.AppendLine(new string('-', widths.Sum() + (widths.Length - 1) * 2));
            }

            builder.AppendLine(FormatRow(rows[i]));

            if (i == 0)
            {
                builder.AppendLine(new string('-', widths.Sum() + (widths.Length - 1) * 2));
            }
        }

        return builder.ToString().TrimEnd();

        string FormatRow(string[] row)
        {
            // The first and last column are left aligned, the numeric columns in between are right aligned.
            var cells = row.Select((cell, column) =>
                column == 0 || column == row.Length - 1 ? cell.PadRight(widths[column]) : cell.PadLeft(widths[column]));

            return string.Join("  ", cells).TrimEnd();
        }
    }

    private static string[] GetRow(BlobKindStats stats)
    {
        return
        [
            stats.Kind,
            stats.Count.ToString("N0", CultureInfo.InvariantCulture),
            stats.TotalBytes.GetPrettyBytes(),
            stats.AverageBytes.GetPrettyBytes(),
            stats.LargestBytes.GetPrettyBytes(),
            string.Join(", ", stats.AccessTierCounts
                .OrderBy(pair => pair.Key, StringComparer.Ordinal)
                .Select(pair => $"{pair.Key}: {pair.Value.ToString("N0", CultureInfo.InvariantCulture)}")),
        ];
    }
}
