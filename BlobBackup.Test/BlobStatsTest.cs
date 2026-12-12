using Microsoft.Extensions.DependencyInjection;
using System.Globalization;
using Xunit;

namespace BlobBackup.Test;

public class BlobStatsTest
{
    private const string FOLDER = "my-backup";

    [Theory]
    [InlineData("my-backup/main-cipher-key", "main-cipher-key")]
    [InlineData("my-backup/main-cipher-key-backups/123", "main-cipher-key-backups")]
    [InlineData("my-backup/index", "index")]
    [InlineData("my-backup/index-backups/123", "index-backups")]
    [InlineData("my-backup/shards/0123", "shards")]
    [InlineData("my-backup/hot-shards/0123", "hot-shards")]
    [InlineData("my-backup/shard-tokens/0123", "shard-tokens")]
    [InlineData("my-backup/shards-changed", "shards-changed")]
    [InlineData("my-backup/something-else", "other")]
    [InlineData("my-backup/shards", "other")]
    [InlineData("my-backup/index/123", "other")]
    [InlineData("my-backup/unknown-folder/shards/123", "other")]
    public void GetKind(string blobName, string expected)
    {
        Assert.Equal(expected, BlobStats.GetKind(FOLDER, blobName));
    }

    [Fact]
    public void GetKindOfBlobStorageFolderWithSlashes()
    {
        Assert.Equal("shards", BlobStats.GetKind("E:/bb/3", "E:/bb/3/shards/0123"));
        Assert.Equal("index", BlobStats.GetKind("a/b", "a/b/index"));
    }

    [Fact]
    public void CreateGroupsBlobsByKind()
    {
        var items = new IBlobHierarchyItem[]
        {
            new Item("my-backup/main-cipher-key", 100, "Hot"),
            new Item("my-backup/index", 1_000, "Hot"),
            new Item("my-backup/index-backups/1", 900, "Hot"),
            new Item("my-backup/index-backups/2", 1_000, "Hot"),
            new Item("my-backup/shards/a", 500, "Archive"),
            new Item("my-backup/shards/b", 300, "Archive"),
            new Item("my-backup/shards/c", 100, "Cool"),
            new Item("my-backup/shards/d", 200, null),
            new Item("my-backup/hot-shards/a", 500, "Hot"),
            new Item("my-backup/shard-tokens/a", 10, "Hot"),
            new Item("my-backup/shards-changed", 0, "Hot"),
            new Item("my-backup/other-file", 7, "Hot"),
        };

        var stats = BlobStats.Create(FOLDER, items);

        // Only kinds with files are included, in a fixed order.
        Assert.Equal(
            new[] { "main-cipher-key", "index", "index-backups", "shard-tokens", "shards", "hot-shards", "shards-changed", "other" },
            stats.Kinds.Select(kind => kind.Kind).ToArray());

        var shards = stats.Kinds.Single(kind => kind.Kind == "shards");
        Assert.Equal(4, shards.Count);
        Assert.Equal(1_100, shards.TotalBytes);
        Assert.Equal(275, shards.AverageBytes);
        Assert.Equal(500, shards.LargestBytes);
        Assert.Equal(3, shards.AccessTierCounts.Count);
        Assert.Equal(2, shards.AccessTierCounts["Archive"]);
        Assert.Equal(1, shards.AccessTierCounts["Cool"]);
        Assert.Equal(1, shards.AccessTierCounts[BlobStats.UNKNOWN_ACCESS_TIER]);

        Assert.Equal(12, stats.Total.Count);
        Assert.Equal(100 + 1_000 + 900 + 1_000 + 1_100 + 500 + 10 + 0 + 7, stats.Total.TotalBytes);
        Assert.Equal(1_000, stats.Total.LargestBytes);
        Assert.Equal(8, stats.Total.AccessTierCounts["Hot"]);
        Assert.Equal(2, stats.Total.AccessTierCounts["Archive"]);
        Assert.Equal(1, stats.Total.AccessTierCounts["Cool"]);
        Assert.Equal(1, stats.Total.AccessTierCounts[BlobStats.UNKNOWN_ACCESS_TIER]);
    }

    [Fact]
    public void CreateWithoutBlobs()
    {
        var stats = BlobStats.Create(FOLDER, []);

        Assert.Empty(stats.Kinds);
        Assert.Equal(0, stats.Total.Count);
        Assert.Equal(0, stats.Total.TotalBytes);
        Assert.Equal(0, stats.Total.AverageBytes);
        Assert.Contains("No files found", stats.Format());
        Assert.Contains(FOLDER, stats.Format());
    }

    [Fact]
    public void FormatContainsAllKindsAndTotals()
    {
        // The formatting of bytes depends on the current culture.
        var originalCulture = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;

        try
        {
            AssertFormat();
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
        }
    }

    private static void AssertFormat()
    {
        var stats = BlobStats.Create(FOLDER, new IBlobHierarchyItem[]
        {
            new Item("my-backup/index", 2_048, "Hot"),
            new Item("my-backup/shards/a", 3 * 1024 * 1024, "Archive"),
            new Item("my-backup/shards/b", 1024 * 1024, "Archive"),
        });

        var lines = stats.Format().Split(Environment.NewLine);

        Assert.Contains(lines, line => line.Contains("Kind") && line.Contains("Files") && line.Contains("Access tiers"));
        Assert.Contains(lines, line => line.StartsWith("index") && line.Contains("2.00 KiB") && line.Contains("Hot: 1"));
        Assert.Contains(lines, line => line.StartsWith("shards") && line.Contains("4.00 MiB") && line.Contains("2.00 MiB") && line.Contains("Archive: 2"));
        Assert.Contains(lines, line => line.StartsWith("total") && line.Contains("3") && line.Contains("Archive: 2, Hot: 1"));
        Assert.DoesNotContain(lines, line => line.StartsWith("hot-shards"));
    }

    [Theory]
    [ClassData(typeof(Seeds))]
    public async Task GetStatsOfUploadedBlobs(int seed)
    {
        var random = seed.GetRandom();

        await TestHelper.RunWithServiceProvider(random, async serviceProvider =>
        {
            var blobProvider = serviceProvider.GetRequiredService<BlobProvider>();
            var statsProvider = serviceProvider.GetRequiredService<StatsProvider>();

            var empty = await statsProvider.GetStats();
            Assert.Equal(0, empty.Total.Count);

            await blobProvider.UploadIndex(random.GetIndexData());
            await blobProvider.SetShardsChanged(true);
            var shardIds = new HashSet<ShardId>();

            while (shardIds.Count < 3)
            {
                var shardId = random.GetShardId();

                if (shardIds.Add(shardId))
                {
                    await blobProvider.UploadShard(shardId, random.GetBytes());
                    await blobProvider.UploadShardToken(shardId, random.GetShardToken());
                }
            }

            var stats = await statsProvider.GetStats();

            // Uploading the index also uploads a backup of the index.
            Assert.Equal(
                new[] { "index", "index-backups", "shard-tokens", "shards", "shards-changed" },
                stats.Kinds.Select(kind => kind.Kind).ToArray());
            Assert.Equal(1, stats.Kinds.Single(kind => kind.Kind == "index").Count);
            Assert.Equal(1, stats.Kinds.Single(kind => kind.Kind == "index-backups").Count);
            Assert.Equal(3, stats.Kinds.Single(kind => kind.Kind == "shard-tokens").Count);
            Assert.Equal(3, stats.Kinds.Single(kind => kind.Kind == "shards").Count);
            Assert.Equal(0, stats.Kinds.Single(kind => kind.Kind == "shards-changed").TotalBytes);
            Assert.All(stats.Kinds.Where(kind => kind.Kind != "shards-changed"), kind => Assert.True(kind.TotalBytes > 0));
            Assert.Equal(stats.Kinds.Sum(kind => kind.Count), stats.Total.Count);
            Assert.Equal(stats.Kinds.Sum(kind => kind.TotalBytes), stats.Total.TotalBytes);

            // Listing the shard tokens must not include the other blobs in the blob storage folder.
            var shardTokens = new List<ShardId>();

            await foreach (var (shardId, _) in blobProvider.DownloadShardTokens())
            {
                shardTokens.Add(shardId);
            }

            Assert.Equal(shardIds.Count, shardTokens.Count);
            Assert.True(shardIds.SetEquals(shardTokens));
        });
    }

    private record Item(string BlobName, long Length, string? AccessTier) : IBlobHierarchyItem;
}
