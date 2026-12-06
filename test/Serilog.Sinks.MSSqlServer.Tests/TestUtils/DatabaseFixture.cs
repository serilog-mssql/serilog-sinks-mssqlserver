using System;
using System.Globalization;
using System.Linq;
using Dapper;
using Microsoft.Data.SqlClient;
using static System.FormattableString;

namespace Serilog.Sinks.MSSqlServer.Tests.TestUtils
{
    public sealed class DatabaseFixture : IDisposable
    {

        private const string _localDbMasterConnectionString = @"Data Source=(localdb)\MSSQLLocalDB;Initial Catalog=Master;Integrated Security=True;Connect Timeout=120";
        private const string _createLogEventsDatabase = @"
EXEC ('CREATE DATABASE [{0}] ON PRIMARY
	(NAME = [{0}],
	FILENAME =''{1}'',
	SIZE = 25MB,
	MAXSIZE = 50MB,
	FILEGROWTH = 5MB )')";

        /// <summary>
        /// Optional connection string used instead of the Windows LocalDB default.
        /// Set this to run the database tests against another SQL Server instance,
        /// for example a SQL Server container on macOS or Linux. The initial catalog
        /// is ignored; the fixture selects the master and LogTest databases itself.
        /// </summary>
        private static readonly string _connectionStringEnvironmentVariable = "MSSQLSERVER_TEST_CONNECTION_STRING";

        private static readonly string _masterConnectionString = CreateMasterConnectionString();

        private static readonly string _databaseFileNameQuery = Invariant($@"SELECT CONVERT(VARCHAR(255), SERVERPROPERTY('instancedefaultdatapath')) + '{Database}.mdf' AS Name");
        private static readonly string _dropLogEventsDatabase = Invariant($@"
ALTER DATABASE [{Database}]
SET SINGLE_USER
WITH ROLLBACK IMMEDIATE
DROP DATABASE [{Database}]
");

        public static string Database => "LogTest";
        public static string LogTableName => "LogEvents";
        public static string LogEventsConnectionString => CreateLogEventsConnectionString();

        public DatabaseFixture()
        {
            if (!IsWindows && GetConfiguredConnectionString() == null)
            {
                throw new InvalidOperationException(
                    $"The database tests use LocalDB, which is only available on Windows. "
                    + $"Set the {_connectionStringEnvironmentVariable} environment variable to a SQL Server "
                    + "connection string (see DEVELOPMENT.md) before running the database tests.");
            }

            CreateDatabase();
        }

        public void Dispose()
        {
            DeleteDatabase();
        }

        private static string CreateMasterConnectionString()
        {
            var configuredConnectionString = GetConfiguredConnectionString();
            if (configuredConnectionString == null)
                return _localDbMasterConnectionString;

            return new SqlConnectionStringBuilder(configuredConnectionString)
            {
                InitialCatalog = "master"
            }.ConnectionString;
        }

        private static string CreateLogEventsConnectionString()
        {
            var configuredConnectionString = GetConfiguredConnectionString();
            if (configuredConnectionString == null)
                return Invariant($@"Data Source=(localdb)\MSSQLLocalDB;Initial Catalog={Database};Integrated Security=True");

            return new SqlConnectionStringBuilder(configuredConnectionString)
            {
                InitialCatalog = Database
            }.ConnectionString;
        }

        private static string GetConfiguredConnectionString()
        {
            var connectionString = Environment.GetEnvironmentVariable(_connectionStringEnvironmentVariable);
            return string.IsNullOrWhiteSpace(connectionString) ? null : connectionString;
        }

        private static bool IsWindows => Environment.OSVersion.Platform == PlatformID.Win32NT;

        public static void DropTable(string tableName = null)
        {
            using (var conn = new SqlConnection(LogEventsConnectionString))
            {
                var actualTableName = string.IsNullOrEmpty(tableName) ? LogTableName : tableName;
                conn.Execute(Invariant($"IF OBJECT_ID('{actualTableName}', 'U') IS NOT NULL DROP TABLE {actualTableName};"));
            }
        }

        private static void DeleteDatabase()
        {
            using (var conn = new SqlConnection(_masterConnectionString))
            {
                conn.Open();
                var databases = conn.Query("select name from sys.databases");

                if (databases.Any(d => d.name == Database)) conn.Execute(_dropLogEventsDatabase);
            }
        }

        private static void CreateDatabase()
        {
            DeleteDatabase();

            using (var conn = new SqlConnection(_masterConnectionString))
            {
                conn.Open();
                // ReSharper disable once PossibleNullReferenceException
                var filename = conn.Query<FileName>(_databaseFileNameQuery).FirstOrDefault().Name;
                var createDatabase = string.Format(CultureInfo.InvariantCulture, _createLogEventsDatabase, Database, filename);

                conn.Execute(createDatabase);
            }
        }
    }
}
