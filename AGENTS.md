# Agent notes

## Running the unit tests

The tests in `BlobBackup.Test` talk to a real Azure Storage emulator (`UseDevelopmentStorage=true`, blob endpoint `127.0.0.1:10000`). **Start [Azurite](https://learn.microsoft.com/en-us/azure/storage/common/storage-use-azurite) before running `dotnet test`.**

Without Azurite the tests do not fail fast: they hang while retrying the connection to port 10000. If a test run seems stuck, check that Azurite is listening.

```
npx azurite --silent --skipApiVersionCheck --location <scratch folder> --blobPort 10000 --queuePort 10001 --tablePort 10002
```

- Use a scratch folder outside the repo for `--location` so Azurite's data files don't end up in git.
- The full suite takes about 3 minutes, so run it in the background.
- Stop Azurite when you are done, but only if you started it yourself.
