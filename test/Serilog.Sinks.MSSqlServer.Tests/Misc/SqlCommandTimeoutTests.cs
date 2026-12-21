using System;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Dapper;
using Microsoft.Data.SqlClient;
using Serilog.Events;
using Serilog.Sinks.MSSqlServer.Tests.TestUtils;
using Xunit;
using Xunit.Abstractions;

namespace Serilog.Sinks.MSSqlServer.Tests.Misc
{
    [Trait(TestCategory.TraitName, TestCategory.Integration)]
    public class SqlCommandTimeoutTests : DatabaseTestsBase
    {
        private const int _sqlCommandTimeoutSeconds = 1;
        private const int _sqlTimeoutErrorNumber = -2;
        private const string _triggerName = "SlowInsertTrigger";

        public SqlCommandTimeoutTests(ITestOutputHelper output) : base(output)
        {
        }

        [Fact]
        public async Task SqlCommandTimeoutAppliesToInsertStatementPath()
        {
            // Arrange
            CreateLogTable();
            CreateSlowInsertTrigger();
            var options = CreateSinkOptions(useSqlBulkCopy: false);
            using (var sink = new MSSqlServerSink(DatabaseFixture.LogEventsConnectionString, options,
                CultureInfo.InvariantCulture))
            {
                // Act
                var exception = await Record.ExceptionAsync(() => sink.EmitBatchAsync(CreateLogEvents()));

                // Assert
                Assert.NotNull(exception);
                Assert.True(IsSqlTimeoutException(exception),
                    $"Expected a SQL timeout (error number {_sqlTimeoutErrorNumber}) but got: {exception}");
            }
        }

        [Fact]
        public async Task SqlCommandTimeoutAppliesToSqlBulkCopyPath()
        {
            // Arrange
            CreateLogTable();
            CreateSlowInsertTrigger();
            var options = CreateSinkOptions(useSqlBulkCopy: true);
            using (var sink = new MSSqlServerSink(DatabaseFixture.LogEventsConnectionString, options,
                CultureInfo.InvariantCulture))
            {
                // Act
                var exception = await Record.ExceptionAsync(() => sink.EmitBatchAsync(CreateLogEvents()));

                // Assert
                Assert.NotNull(exception);
                Assert.True(IsSqlTimeoutException(exception),
                    $"Expected a SQL timeout (error number {_sqlTimeoutErrorNumber}) but got: {exception}");
            }
        }

        private static MSSqlServerSinkOptions CreateSinkOptions(bool useSqlBulkCopy) =>
            new MSSqlServerSinkOptions
            {
                TableName = DatabaseFixture.LogTableName,
                UseSqlBulkCopy = useSqlBulkCopy,
                SqlCommandTimeout = _sqlCommandTimeoutSeconds
            };

        private static void CreateLogTable()
        {
            using (var setupSink = new MSSqlServerSink(
                DatabaseFixture.LogEventsConnectionString,
                new MSSqlServerSinkOptions
                {
                    TableName = DatabaseFixture.LogTableName,
                    AutoCreateSqlTable = true
                },
                CultureInfo.InvariantCulture))
            {
                // The sink constructor creates the table; no events need to be written.
            }
        }

        private static void CreateSlowInsertTrigger()
        {
            using (var conn = new SqlConnection(DatabaseFixture.LogEventsConnectionString))
            {
                conn.Execute($"DROP TRIGGER IF EXISTS [{_triggerName}];");
                conn.Execute($@"
CREATE TRIGGER [{_triggerName}] ON [{DatabaseFixture.LogTableName}]
AFTER INSERT
AS
BEGIN
    WAITFOR DELAY '00:00:05';
END");
            }
        }

        private static bool IsSqlTimeoutException(Exception exception)
        {
            if (exception == null)
            {
                return false;
            }

            if (exception is AggregateException aggregateException &&
                aggregateException.InnerExceptions.Any(IsSqlTimeoutException))
            {
                return true;
            }

            if (exception is SqlException sqlException &&
                (sqlException.Number == _sqlTimeoutErrorNumber ||
                 sqlException.Errors.Cast<SqlError>().Any(error => error.Number == _sqlTimeoutErrorNumber)))
            {
                return true;
            }

            return IsSqlTimeoutException(exception.InnerException);
        }

        private static LogEvent[] CreateLogEvents() =>
            new[] { TestLogEventHelper.CreateLogEvent() };
    }
}
