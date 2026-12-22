# Running the Tests

The database tests need a SQL Server instance:

- On **Windows** they use the installed **LocalDB** (`(localdb)\MSSQLLocalDB`) by default.
- **LocalDB is not available on macOS or Linux.** There you must provide another SQL Server instance, for example a SQL Server container running in Docker.

The instance is configured with the `MSSQLSERVER_TEST_CONNECTION_STRING` environment variable. Unit tests that do not touch the database run on every platform without any setup.

## Prerequisites

- The .NET SDK pinned in `global.json` (currently 11.0.100) plus the runtimes for the target frameworks you want to test (`net10.0` and/or `net11.0`).
- [Docker](https://www.docker.com/products/docker-desktop/) (or a compatible runtime) for the database tests on macOS/Linux.

The `net472` target can only run on Windows. On macOS and Linux the tests run for `net10.0` and `net11.0`.

## Start SQL Server in Docker (macOS/Linux)

The examples use `<your-sql-server-user-password>` as a placeholder for the
password of the SQL Server `sa` user. Replace it with a password of your choice
before running the commands, and use the same value in the connection string and
in the IDE settings.

Start a container once and leave it running. The container is reused for later test runs:

```bash
docker run -d --name serilog-mssqlserver-tests \
  -e ACCEPT_EULA=Y \
  -e MSSQL_SA_PASSWORD='<your-sql-server-user-password>' \
  -p 14333:1433 \
  mcr.microsoft.com/mssql/server:2025-latest
```

Wait until SQL Server accepts connections. Either watch the log until it says
`SQL Server is now ready for client connections.` (stop watching with `Ctrl+C`):

```bash
docker logs -f serilog-mssqlserver-tests
```

or run a query against it until it succeeds:

```bash
docker exec serilog-mssqlserver-tests \
  /opt/mssql-tools18/bin/sqlcmd \
  -S localhost -U sa -P '<your-sql-server-user-password>' -C -Q 'SELECT 1'
```

The container name, host port and password are arbitrary, but they must match the connection string below. To stop or remove the container:

```bash
docker stop serilog-mssqlserver-tests
docker rm -f serilog-mssqlserver-tests
```

Notes:

- Port `14333` avoids a collision with a local SQL Server on `1433`. If the port is already in use, choose another one and update the connection string.
- On Apple Silicon the SQL Server image runs through amd64 emulation. Docker prints a platform warning; this is expected and the tests pass, but the run may be slower.
- On Windows the Docker step is not required; LocalDB is used unless the environment variable is set.

## Set the Connection String

The database tests read the connection string from the `MSSQLSERVER_TEST_CONNECTION_STRING` environment variable. For the container above:

```text
Server=127.0.0.1,14333;User Id=sa;Password=<your-sql-server-user-password>;TrustServerCertificate=True;Encrypt=False
```

`TrustServerCertificate=True` (or `Encrypt=False`) is required because the container uses a self-signed certificate.

The fixture creates and drops the `LogTest` database itself, so the initial catalog in the connection string is ignored.

Without the environment variable, the tests use LocalDB on Windows and fail with an explanatory error on macOS/Linux.

### Terminal

```bash
export MSSQLSERVER_TEST_CONNECTION_STRING='Server=127.0.0.1,14333;User Id=sa;Password=<your-sql-server-user-password>;TrustServerCertificate=True;Encrypt=False'
dotnet test test/Serilog.Sinks.MSSqlServer.Tests/Serilog.Sinks.MSSqlServer.Tests.csproj --framework net10.0
```

## Run the Tests from the IDE

On macOS, applications started from the Dock or Finder do not inherit environment
variables exported in a terminal. Put the variable into a `.runsettings` file
instead (see below). If `local.runsettings` exists in the test project directory, the
test project references it automatically, so Rider and Visual Studio need no
further configuration.

### Rider

If `local.runsettings` exists in the test project directory, the tests should work
directly from the gutter icons. If they still fail, reload the project so Rider
re-evaluates the `RunSettingsFilePath` property.

As an alternative, set the variable in the unit test runner settings:

1. Open **Settings | Build, Execution, Deployment | Unit Testing | Test Runner** (search for "Test Runner" in Settings).
2. Add the variable under **Environment variables**:
   `MSSQLSERVER_TEST_CONNECTION_STRING=Server=127.0.0.1,14333;User Id=sa;Password=<your-sql-server-user-password>;TrustServerCertificate=True;Encrypt=False`
3. Save it in the *Solution personal* layer if you do not want to commit it.
4. Run the tests with the gutter icons or from the **Unit Tests** window.

### Visual Studio

If `local.runsettings` exists in the test project directory, it is applied automatically
through the `RunSettingsFilePath` project property. Alternatively, select it via
**Test | Configure Run Settings | Select Solution Wide runsettings File**.

### Run Settings File

A `.runsettings` file can set the environment variable for all IDEs and for the
`dotnet` CLI. In the XML example the placeholder is written as
`&lt;your-sql-server-user-password&gt;` because `<` and `>` must be escaped in
XML text:

```xml
<?xml version="1.0" encoding="utf-8"?>
<RunSettings>
  <RunConfiguration>
    <EnvironmentVariables>
      <MSSQLSERVER_TEST_CONNECTION_STRING>Server=127.0.0.1,14333;User Id=sa;Password=&lt;your-sql-server-user-password&gt;;TrustServerCertificate=True;Encrypt=False</MSSQLSERVER_TEST_CONNECTION_STRING>
    </EnvironmentVariables>
  </RunConfiguration>
</RunSettings>
```

Save it as `local.runsettings` in the test project directory. This file is ignored by
Git because it contains the database password. The test project automatically
uses the file when it exists (`RunSettingsFilePath` in the `.csproj`), so both the
IDE test runner and `dotnet test` pick it up without passing `--settings`
explicitly:

```bash
dotnet test test/Serilog.Sinks.MSSqlServer.Tests/Serilog.Sinks.MSSqlServer.Tests.csproj --framework net10.0
```

The runnable sample projects in `sample/` can also use the same `local.runsettings`
file. When `MSSQLSERVER_TEST_CONNECTION_STRING` is not already set, they load the
value from a nearby `local.runsettings` (including
`test/Serilog.Sinks.MSSqlServer.Tests/local.runsettings`) and use it as their SQL
Server connection string. This allows running samples against the same local SQL
Server/Docker setup as the integration tests.

## Troubleshooting

- **`Bind for 0.0.0.0:14333 failed: port is already allocated`** – another container or process uses the port. Choose a free port (`docker run -p <port>:1433`) and update the connection string.
- **Docker daemon is not running** – start Docker Desktop (or the Docker daemon) and try again.
- **Tests fail with `LocalDB is not supported`** – the `MSSQLSERVER_TEST_CONNECTION_STRING` variable is not set in the process that runs the tests. Create `local.runsettings` in the test project directory (see above); the project picks it up automatically. On macOS the variable must not be set only in the terminal.
- **IDE still fails after creating `local.runsettings`** – reload/refresh the project so the IDE re-evaluates the `RunSettingsFilePath` condition, or select the file manually in the IDE's unit testing settings.
- **Authentication or certificate errors** – verify the `sa` password and add `TrustServerCertificate=True` (and/or `Encrypt=False`) to the connection string.

# Creating Releases

## Creating a Pre-release (-dev suffix)

Whenever the `dev` branch is updated (after merging a pull request), the `Release` action is triggered. This action builds a nuget package with a prerelease identifier of the format `-dev-nnnnn` appended to the version number. This package is automatically published on nuget.org.

## Creating a latest Release

### Normal Update (no major version change)

1. On the `dev` branch, update CHANGES.md and `VersionPrefix` in Serilog.Sinks.MSSqlServer.csproj.

1. Create a PR to merge the `dev` branch into `main`. The `Release` action will be triggered. This action builds a nuget package and publishes it on nuget.org. Additionally a release is created in the GitHub repo. The release summary will be taken from the description of the PR, so best thing is to put something similar to the version summary in CHANGES.md in there.

1. After the release is done, increase the patch version number in `VersionPrefix` in Serilog.Sinks.MSSqlServer.csproj on the `dev` branch. This ensures that the next dev release will have a higher version number than the latest release.

### Major Release (major version change)

1. On the `dev` branch, update CHANGES.md and increase the major version in `VersionPrefix` in Serilog.Sinks.MSSqlServer.csproj. Also set `EnablePackageValidation` to false because on an intial release of a new major version you don't have a baseline version yet on nuget.org to compare with.

1. Create a PR to merge the `dev` branch into `main`. The `Release` action will be triggered. This works the same as described above under [Normal Update](#normal-update-no-major-version-change).

1. After the release is done make some changes in Serilog.Sinks.MSSqlServer.csproj on the `dev` branch. Set `EnablePackageValidation` back to true and `PackageValidationBaselineVersion` to the version of the new major release you just created (e.g. 7.0.0). Then also increase the patch version number in `VersionPrefix` (e.g. 7.0.1).
