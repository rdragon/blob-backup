# Blob Backup
Store long-term backups in the Azure Blob Storage archive access tier.

## Quick Start
- Install the [.NET 11.0 SDK](https://dotnet.microsoft.com/download/dotnet/11.0)
- Obtain an [Azure Blob Storage](https://azure.microsoft.com/en-us/services/storage/blobs/#get-started) connection string
- Backup the `.git` folder: `dotnet run --project BlobBackup -- .git git -cc`. When asked for a connection string, paste the connection string from the previous step. When asked for a cipher key, enter any string.

> [!WARNING]
> Remember your cipher key (and keep it safe). If you lose it, your backup cannot be restored. The cipher key protects the main cipher key (the `main-cipher-key` file in the blob storage), which in turn encrypts all other backup data.

See [Examples](#examples) for more commands, including how to restore a backup.

## Features
- Optimized for a small number of Blob Storage read and write operations by bundling the backed up data into large blobs of around 512 MiB, called shards (see [Chunks and shards](#chunks-and-shards)). This decreases the Azure costs.
- Very low [storage costs](https://azure.microsoft.com/en-us/pricing/details/storage/blobs). Prices vary by region and change over time.
- [AES-256](https://en.wikipedia.org/wiki/Advanced_Encryption_Standard) is used to encrypt the files that are uploaded to the Blob Storage.
- [GZip](https://www.gzip.org/) or [7-Zip](https://www.7-zip.org/) (if installed) can be used to compress the files that are uploaded to the Blob Storage.
- You can change your cipher key at any moment, because the main cipher key (which is used to encrypt all backup data) is stored in an encrypted file in the Blob Storage.
- Incremental backups: only new and changed files are transferred when you backup the same folder again.
- Files with the same byte contents only take up space once in the backup.
- The contents of a renamed or moved file do not need to be uploaded again if the file had already been backed up before.
- Instead of using the Azure Blob Storage archive access tier you can also use the cool or hot tiers.
- Instead of using the Azure Blob Storage you can also use the file system as backup medium.
- Specific files or folders can be excluded from the backup by adding a `.bbignore` file.
- The application is cross-platform. It has been tested on Windows and Mac. It should also run on Linux.

## Command Line Arguments
Usage: `blob-backup <file-system-folder> <blob-storage-folder> [options]`
- `<file-system-folder>`: Required. The folder to backup or restore.
- `<blob-storage-folder>`: Required. The blob storage folder to use. This is a name (prefix) inside the blob container that you choose. All files of one backup are stored below this folder, so one container can hold several independent backups, each with its own `<blob-storage-folder>`.

| Argument | Description |
| --- | --- |
| `-?` or `-h` or `--help`          | Show help information |
| `-at <tier>` or `--access-tier <tier>`   | The access tier to use for the shards. Possible values: archive, cool, hot. Archive is the default value. |
| `-c <name>` or `--container <name>`      | The name of the blob container to use. Defaults to "blob-backup". |
| `-cc` or `--create-container`     | Create the blob container (if it doesn't exist) before any other operation is done. |
| `-ck` or `--change-key`           | Change the cipher key. No backup or restore is done. After changing the cipher key you manually need to remove the old main cipher key backup, otherwise you can still obtain the main cipher key by using the old cipher key and the backup. |
| `-cs` or `--copy-shards`          | Copy the shards to the hot access tier (the first stage of a restore, see [Restore operation](#restore-operation)). No backup or restore is done. |
| `-ds` or `--delete-secrets`       | Delete the saved secrets so that new secrets can be submitted. Only the secrets for the current secrets identifier (see `--secret`) are deleted. |
| `-f` or `--fake`                  | Do not upload anything, but show what would have been done. |
| `-na` or `--no-azure`             | Do not use Azure but use the file system instead. Use a full path as `<blob-storage-folder>` and the backup is stored in that folder. You are still asked for a connection string the first time; enter `UseDevelopmentStorage=true`. |
| `-nc` or `--no-compression`       | Do not compress shards. |
| `-pi` or `--print-index`          | Print the relative paths of all files in the index. No backup or restore is done. |
| `-r` or `--restore`               | Restore the file system folder (instead of doing a backup). The folder needs to be empty. |
| `-ri` or `--reset-index`          | Replace the shard tokens in the index by the shard tokens found in the `shard-tokens` folder in the blob storage. Also, file tokens that reference non-existing chunks are deleted. |
| `-rp <path>` or `--restore-prefix <path>` | Only restore the files of which the relative path starts with the given path. |
| `-s <identifier>` or `--secrets <identifier>`  | The secrets to use. For each identifier the secrets are stored separately. Defaults to "default". Use different identifiers to back up to different storage accounts or with different cipher keys. |
| `-sf <path>` or `--secrets-folder <path>` | The folder to store the secrets. Defaults to the folder `blob-backup` inside the local application data folder (e.g. `%LOCALAPPDATA%\blob-backup` on Windows). The secrets for each identifier are stored in a subfolder. |
| `-smk` or `--set-main-key`        | Set the main cipher key. This command is only for debugging, as you normally do not know the main cipher key. No backup or restore is done. |
| `-st` or `--stats`                | Print an overview of the files in the blob storage folder: for each kind of file (see [Files](#files)) the number of files, the total, average and largest size, and the access tiers. The cipher key is not needed. No backup or restore is done. See [Examples](#examples). |
| `-ss <MiB>` or `--shard-size <MiB>`     | The target shard size. Defaults to 512 MiB. If you change the shard size of an existing backup then files larger than the shard size need to be uploaded again after an index reset. |
| `-v` or `--verbose`               | Print debugging information. |
| `-7` or `--7zip`                  | Use 7-Zip to compress the files. To use this feature the program 7-Zip needs to be installed on the system and the PATH environment variable needs to include the path to the `7z` executable. |

## Examples
In these examples `blob-backup` stands for the built program. When running from source, use `dotnet run --project BlobBackup --` instead.

Back up a folder (add `-cc` the first time to create the blob container):

```
blob-backup C:\data my-backup
```

Show what would be uploaded without uploading anything:

```
blob-backup C:\data my-backup --fake
```

Show how many files are stored in the blob storage and how large they are:

```
blob-backup C:\data my-backup --stats
```

The sizes are the sizes of the files as they are stored in the blob storage, so after compression and encryption. For example:

```
Files in blob storage folder 'my-backup':

Kind                     Files  Total size     Average   Largest  Access tiers
------------------------------------------------------------------------------
main-cipher-key              1        96 B        96 B      96 B  Hot: 1
main-cipher-key-backups      1        96 B        96 B      96 B  Hot: 1
index                        1       640 B       640 B     640 B  Hot: 1
index-backups                1       640 B       640 B     640 B  Hot: 1
shard-tokens                 5       960 B       192 B     256 B  Hot: 5
shards                       5    5.28 MiB    1.06 MiB  1.28 MiB  Hot: 5
------------------------------------------------------------------------------
total                       14    5.29 MiB  386.63 KiB  1.28 MiB  Hot: 14
```

Only kinds of files that exist are listed. Files that are not recognized are listed as `other`. When using Azure, the access tiers show which files are in the archive tier and which have been copied to the hot tier.

Restore a backup. This takes two steps because the shards are in the archive access tier. First start copying the shards to the hot access tier, which can take up to 15 hours:

```
blob-backup C:\restored my-backup --copy-shards
```

When the copying has finished, restore into an empty folder. If you start too early the restore stops with an error about the copy status of a shard, and you can simply try again later:

```
blob-backup C:\restored my-backup --restore
```

To only restore some of the files, for example everything inside the folder `photos/2020`, add a restore prefix. The prefix is a relative path with `/` as the path delimiter. Use the same prefix in both steps, so that only the shards that are needed are copied:

```
blob-backup C:\restored my-backup --copy-shards --restore-prefix photos/2020
blob-backup C:\restored my-backup --restore --restore-prefix photos/2020
```

## Costs
The storage costs of the archive access tier are low, but other charges can apply, so check the [Azure pricing](https://azure.microsoft.com/en-us/pricing/details/storage/blobs) for your region:

- Restoring requires copying the shards to the hot access tier, and reading data from the archive tier is billed per gigabyte and per operation.
- The shards in the hot access tier are not removed automatically, so remove them if you no longer need them (the `hot-shards` folder, see [Files](#files)) to avoid paying hot tier storage costs.
- Blobs in the archive tier that are deleted or moved to another tier within the minimum retention period (180 days at the time of writing) are charged an early deletion fee.

## Known Bugs / Limitations
- If you delete a file the size of the backup does not decrease. This is because removing unreferenced chunks is not implemented yet.
- The application has high memory usage. More than 6 GB is possible. One way to solve this is to replace byte array operations with stream operations.
- Almost no [key stretching](https://en.wikipedia.org/wiki/Key_stretching) is done on the cipher key. If you do not provide a 32 byte key then SHA-256 is used to obtain a 32 byte key.
- On non-Windows systems the connection string and cipher key are stored on the file system with almost no protection. They are stored encrypted, but the encryption key can be found in the source code of this application. On Windows the class [ProtectedData](https://docs.microsoft.com/en-us/dotnet/api/system.security.cryptography.protecteddata) is used instead.
- Empty folders are not included in the backup.
- You cannot backup the root folder (e.g. `C:\` in Windows).

## Technical Overview
### Chunks and shards
Two terms are used throughout this document and in the command line arguments:

- A **chunk** is a piece of a file in the file system folder. A file is cut into chunks of at most the shard size (512 MiB by default). So a small file is a single chunk and a large file is several chunks, where only the last chunk can be smaller than the shard size. Each chunk is identified by a chunk ID, which is a prefix of the SHA-256 hash of its contents. This is what makes it possible to store identical contents only once, and to skip contents that were already backed up.
- A **shard** is a single blob in the Blob Storage that is the unit of upload, download and access tiering. A shard is made by concatenating chunks, then compressing and encrypting the result. The backup fills a shard with new chunks (from one or more files) until it reaches the shard size, so most shards are around 512 MiB. Each shard is identified by a random shard ID.

In short: **files are split into chunks, and chunks are packed into shards.**

For example, with the default shard size, a 1.2 GiB file `video.mp4` and two small files `a.txt` and `b.txt` that are new to the backup could end up like this:

| Shard | Contains |
| --- | --- |
| shard 1 | `video.mp4` chunk 1 (512 MiB) |
| shard 2 | `video.mp4` chunk 2 (512 MiB) |
| shard 3 | `video.mp4` chunk 3 (the remaining 176 MiB or so), `a.txt` and `b.txt` |

The index remembers which chunks make up each file and which chunks are in each shard. A copy of the latter is stored next to each shard as its shard token, so that the index can be rebuilt (see [Index reset](#index-reset)). A shard itself does not know which files its chunks belong to, so a restore uses the index to look up the chunks of a file and the shards that hold them.

### Files
The following files (or blobs) are stored in the Azure Blob Storage. All paths are relative to the `<blob-storage-folder>`.

| Path | Description |
| --- | --- |
| `main-cipher-key` | Contains the main cipher key that is used to decrypt all other files. This is the only file that is encrypted with the cipher key of the user. |
| `main-cipher-key-backups/<timestamp>` | A copy of the `main-cipher-key` file, written each time the main cipher key is uploaded. These are what you need to remove manually after changing the cipher key (see `--change-key`). |
| `index` | Contains a list of all the files in the file system folder. For each file the following properties are stored: relative path, size, last modified date, and a list of chunk IDs of the chunks that make up the file. The index also contains a list of all the shards. For each shard the following properties are stored: its ID, a compression algorithm, and a list of chunk IDs and chunk lengths of the chunks that make up the shard. |
| `shards/<id>` | A shard contains the contents of multiple files, a single file, or part of a file (see [Chunks and shards](#chunks-and-shards)). Most shards are around 512 MiB in size. A shard does not contain any metadata. Shards are the only files that are stored in the archive access tier. |
| `index-backups/<timestamp>` | A copy of the `index` file, written each time the index is saved. These copies are never removed automatically. |
| `hot-shards/<id>` | A copy of a shard in the hot access tier. Created by `--copy-shards` (the first stage of a restore) and used by the second stage. |
| `shard-tokens/<id>` | Each shard has a corresponding shard token. A shard token contains a list of chunk IDs and chunk sizes of the chunks that make up the shard. It also contains the compression algorithm that was used to compress the shard. Without this file a shard is almost useless, because it is not known where each chunk starts and ends inside the shard. |
| `shards-changed` | An empty file that if exists signals that shards have been added or removed and the `index` file has not been updated yet. |

All files (except for the empty `shards-changed` file) are encrypted before being sent to the Blob Storage.

### Backup operation
Like most operations, this operation starts by downloading the main cipher key and the index. Then all files inside the file system folder are enumerated. If a file with the same relative path, the same size and the same last modified date is found in the index, then the program moves to the next file. Otherwise the file is read and cut into chunks of at most the shard size (512 MiB by default). Chunks that are already in the index (because the same contents were backed up before, in this file or in another) are skipped. New chunks are collected in a buffer, and each time the buffer reaches the shard size it is uploaded to the Blob Storage as a new shard, together with a shard token. Finally the file and its chunk IDs are added to the index.

After all files have been enumerated the operation ends with the following three actions. First any chunks that are still in the buffer are uploaded as a last, smaller shard. Second all files in the index that no longer exist in the file system are removed from the index. Third (and finally) the changed index is saved by uploading it to the Blob Storage.

### Restore operation
The restore operation consists of two stages. In the first stage the shards are copied to the online hot access tier. This is also known as [rehydration](https://docs.microsoft.com/en-us/azure/storage/blobs/storage-blob-rehydration). This is required because you cannot directly download from the offline archive tier. This stage might take up to 15 hours. Use the argument `--copy-shards` to start the rehydration process.

In the second stage all relevant shards are downloaded. For each shard its relevant chunks are temporarily stored on the file system (in a folder next to the file system folder). Then all files in the index are created one by one, by putting the chunks of each file back together in order. Also the last modified date of each file is restored. This stage can be started with the argument `--restore`. 

### The `.bbignore` file
To exclude specific files or folders from the backup you can create a file named `.bbignore`. Put this file in the root of the file system folder. A [regex pattern](https://docs.microsoft.com/en-us/dotnet/standard/base-types/regular-expression-language-quick-reference) can be added to each line of this file. Files with a relative path that match any of these regex patterns will not be included in the backup.

The paths are taken relative to the file system folder. Also, the path delimiter `/` is used in the relative path. For example, if the file system folder has path `C:\data`, then the file `C:\data\folder\file` has relative path `folder/file`. The regex pattern `^folder/file$` would match exactly this file.

### Index reset
If the program stops (e.g. an error occurs) before the index could be saved, then the next time the program automatically starts with an index reset. During an index reset, all shard tokens are downloaded from the blob storage to determine which shards (and therefore which chunks) can be found in the blob storage. The shards in the index are replaced by the found shards.

In addition, during an index reset all file tokens in the index that refer to unknown chunks are removed from the index.

## Development
### Unit tests
To run the unit tests you'll first need to install and start [Azurite](https://learn.microsoft.com/en-us/azure/storage/common/storage-use-azurite). Then run:

```
dotnet test
```

## License
This project is licensed under the [ISC License](LICENSE).

Without Azurite running the tests hang while trying to connect to it. The full test run takes a few minutes.
