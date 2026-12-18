using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Threading.Tasks;
using Moq;
using Serilog.Events;
using Serilog.Sinks.MSSqlServer.Output;
using Serilog.Sinks.MSSqlServer.Platform;
using Serilog.Sinks.MSSqlServer.Platform.SqlClient;
using Serilog.Sinks.MSSqlServer.Tests.TestUtils;
using Xunit;

namespace Serilog.Sinks.MSSqlServer.Tests.Platform
{
    [Trait(TestCategory.TraitName, TestCategory.Unit)]
    public class SqlBulkBatchWriterTests : IDisposable
    {
        private const string _tableName = "TestTableName";
        private const string _schemaName = "TestSchemaName";
        private readonly Mock<IDataTableCreator> _dataTableCreatorMock;
        private readonly Mock<ISqlConnectionFactory> _sqlConnectionFactoryMock;
        private readonly Mock<ILogEventDataGenerator> _logEventDataGeneratorMock;
        private readonly Mock<ISqlConnectionWrapper> _sqlConnectionWrapperMock;
        private readonly Mock<ISqlBulkCopyWrapper> _sqlBulkCopyWrapper;
        private readonly DataTable _dataTable;
        private readonly SqlBulkBatchWriter _sut;
        private bool _disposedValue;

        public SqlBulkBatchWriterTests()
        {
            _dataTableCreatorMock = new Mock<IDataTableCreator>();
            _sqlConnectionFactoryMock = new Mock<ISqlConnectionFactory>();
            _logEventDataGeneratorMock = new Mock<ILogEventDataGenerator>();
            _sqlConnectionWrapperMock = new Mock<ISqlConnectionWrapper>();
            _sqlBulkCopyWrapper = new Mock<ISqlBulkCopyWrapper>();

            _dataTable = new DataTable(_tableName);
            _dataTableCreatorMock = new Mock<IDataTableCreator>();
            _dataTableCreatorMock.Setup(d => d.CreateDataTable())
                .Returns(_dataTable);

            _sqlConnectionFactoryMock.Setup(f => f.Create()).Returns(_sqlConnectionWrapperMock.Object);
            _sqlConnectionWrapperMock.Setup(c => c.CreateSqlBulkCopy(It.IsAny<bool>(),
                It.IsAny<string>())).Returns(_sqlBulkCopyWrapper.Object);

            _sut = new SqlBulkBatchWriter(_tableName, _schemaName, false, _dataTableCreatorMock.Object,
                _sqlConnectionFactoryMock.Object, _logEventDataGeneratorMock.Object, 30);
        }

        [Fact]
        public void InitializeWithoutTableNameThrows()
        {
            Assert.Throws<ArgumentNullException>(() => new SqlBulkBatchWriter(null, _schemaName, false,
                _dataTableCreatorMock.Object, _sqlConnectionFactoryMock.Object, _logEventDataGeneratorMock.Object, 30));
        }

        [Fact]
        public void InitializeWithoutSchemaNameThrows()
        {
            Assert.Throws<ArgumentNullException>(() => new SqlBulkBatchWriter(_tableName, null, false,
                _dataTableCreatorMock.Object, _sqlConnectionFactoryMock.Object, _logEventDataGeneratorMock.Object, 30));
        }

        [Fact]
        public void InitializeWithoutSqlConnectionFactoryThrows()
        {
            Assert.Throws<ArgumentNullException>(() => new SqlBulkBatchWriter(_tableName, _schemaName, false,
                _dataTableCreatorMock.Object, null, _logEventDataGeneratorMock.Object, 30));
        }

        [Fact]
        public void InitializeWithoutLogEventDataGeneratorThrows()
        {
            Assert.Throws<ArgumentNullException>(() => new SqlBulkBatchWriter(_tableName, _schemaName, false,
                _dataTableCreatorMock.Object, _sqlConnectionFactoryMock.Object, null, 30));
        }

        [Fact]
        public void InitializeWithNegativeSqlCommandTimeoutThrows()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new SqlBulkBatchWriter(_tableName, _schemaName, false,
                _dataTableCreatorMock.Object, _sqlConnectionFactoryMock.Object, _logEventDataGeneratorMock.Object, -1));
        }

        [Fact]
        public async Task WriteBatchCallsLogEventDataGeneratorGetColumnsAndValuesForEachLogEvent()
        {
            // Arrange
            var logEvents = CreateLogEvents();

            // Act
            await _sut.WriteBatch(logEvents);

            // Assert
            _logEventDataGeneratorMock.Verify(c => c.GetColumnsAndValues(logEvents[0]), Times.Once);
            _logEventDataGeneratorMock.Verify(c => c.GetColumnsAndValues(logEvents[1]), Times.Once);
        }

        [Fact]
        public async Task WriteBatchCallsSqlConnectionFactoryCreate()
        {
            // Arrange
            var logEvents = CreateLogEvents();

            // Act
            await _sut.WriteBatch(logEvents);

            // Assert
            _sqlConnectionFactoryMock.Verify(f => f.Create(), Times.Once);
        }

        [Fact]
        public async Task WriteBatchCallsSqlConnectionWrapperOpenAsync()
        {
            // Arrange
            var logEvents = CreateLogEvents();

            // Act
            await _sut.WriteBatch(logEvents);

            // Assert
            _sqlConnectionWrapperMock.Verify(c => c.OpenAsync(), Times.Once);
        }

        [Fact]
        public async Task WriteBatchCallsSqlConnectionWrappeCreateSqlBulkCopy()
        {
            // Arrange
            var logEvents = CreateLogEvents();
            var expectedDestinationTableName = string.Format(CultureInfo.InvariantCulture, "[{0}].[{1}]", _schemaName, _tableName);

            // Act
            await _sut.WriteBatch(logEvents);

            // Assert
            _sqlConnectionWrapperMock.Verify(c => c.CreateSqlBulkCopy(false, expectedDestinationTableName), Times.Once);
        }

        [Fact]
        public async Task WriteBatchCallsSqlConnectionWrappeCreateSqlBulkCopyWithDisableTriggersTrue()
        {
            // Arrange
            var logEvents = CreateLogEvents();
            var expectedDestinationTableName = string.Format(CultureInfo.InvariantCulture, "[{0}].[{1}]",
                _schemaName, _tableName);
            var sut = new SqlBulkBatchWriter(_tableName, _schemaName, true,
                _dataTableCreatorMock.Object, _sqlConnectionFactoryMock.Object, _logEventDataGeneratorMock.Object, 30);

            // Act
            await sut.WriteBatch(logEvents);

            // Assert
            _sqlConnectionWrapperMock.Verify(c => c.CreateSqlBulkCopy(true, expectedDestinationTableName), Times.Once);
        }

        [Fact]
        public async Task WriteBatchCallsSqlBulkCopyWrapperAddSqlBulkCopyColumnMappingForEachColumn()
        {
            // Arrange
            const string column1Name = "Colum1";
            const string column2Name = "Colum2";
            var logEvents = CreateLogEvents();
            _dataTable.Columns.Add(new DataColumn(column1Name));
            _dataTable.Columns.Add(new DataColumn(column2Name));

            // Act
            await _sut.WriteBatch(logEvents);

            // Assert
            _sqlBulkCopyWrapper.Verify(c => c.AddSqlBulkCopyColumnMapping(column1Name, column1Name), Times.Once);
            _sqlBulkCopyWrapper.Verify(c => c.AddSqlBulkCopyColumnMapping(column2Name, column2Name), Times.Once);
        }

        [Fact]
        public async Task WriteBatchCallsSqlBulkCopyWrapperWriteToServerAsync()
        {
            // Arrange
            var logEvents = CreateLogEvents();

            // Act
            await _sut.WriteBatch(logEvents);

            // Assert
            _sqlBulkCopyWrapper.Verify(c => c.WriteToServerAsync(_dataTable), Times.Once);
        }

        [Fact]
        public async Task WriteBatchClearsDataTable()
        {
            // Arrange
            var logEvents = CreateLogEvents();

            // Act
            await _sut.WriteBatch(logEvents);

            // Assert
            Assert.Empty(_dataTable.Rows);
        }

        [Fact]
        public async Task WriteBatchRethrowsIfLogEventDataGeneratorMockGetColumnsAndValuesThrows()
        {
            // Arrange
            _logEventDataGeneratorMock.Setup(d => d.GetColumnsAndValues(It.IsAny<LogEvent>()))
                .Callback(() => throw new InvalidOperationException());
            var logEvents = CreateLogEvents();

            // Act + assert
            await Assert.ThrowsAsync<InvalidOperationException>(() => _sut.WriteBatch(logEvents));
        }

        [Fact]
        public async Task WriteBatchRethrowsIfSqlConnectionFactoryCreateThrows()
        {
            // Arrange
            _sqlConnectionFactoryMock.Setup(f => f.Create()).Callback(() => throw new InvalidOperationException());
            var logEvents = CreateLogEvents();

            // Act + assert
            await Assert.ThrowsAsync<InvalidOperationException>(() => _sut.WriteBatch(logEvents));
        }

        [Fact]
        public async Task WriteBatchRethrowsIfSqlConnectionOpenAsyncThrows()
        {
            // Arrange
            _sqlConnectionWrapperMock.Setup(c => c.OpenAsync()).Callback(() => throw new InvalidOperationException());
            var logEvents = CreateLogEvents();

            // Act + assert
            await Assert.ThrowsAsync<InvalidOperationException>(() => _sut.WriteBatch(logEvents));
        }

        [Fact]
        public async Task WriteBatchRethrowsIfSqlBulkCopyWriterAddSqlBulkCopyColumnMappingThrows()
        {
            // Arrange
            _sqlBulkCopyWrapper.Setup(c => c.AddSqlBulkCopyColumnMapping(It.IsAny<string>(), It.IsAny<string>()))
                .Callback(() => throw new InvalidOperationException());
            var logEvents = CreateLogEvents();
            _dataTable.Columns.Add(new DataColumn("ColumnName"));

            // Act + assert
            await Assert.ThrowsAsync<InvalidOperationException>(() => _sut.WriteBatch(logEvents));
        }

        [Fact]
        public async Task WriteBatchRethrowsIfSqlBulkCopyWriterWriteToServerAsyncThrows()
        {
            // Arrange
            _sqlBulkCopyWrapper.Setup(c => c.WriteToServerAsync(It.IsAny<DataTable>()))
                .Callback(() => throw new InvalidOperationException());
            var logEvents = CreateLogEvents();

            // Act + assert
            await Assert.ThrowsAsync<InvalidOperationException>(() => _sut.WriteBatch(logEvents));
        }

        [Fact]
        public async Task WriteBatchSetsSqlBulkCopyTimeout()
        {
            // Arrange
            const int sqlCommandTimeout = 42;
            var logEvents = CreateLogEvents();
            var sut = new SqlBulkBatchWriter(_tableName, _schemaName, false,
                _dataTableCreatorMock.Object, _sqlConnectionFactoryMock.Object, _logEventDataGeneratorMock.Object,
                sqlCommandTimeout);

            // Act
            await sut.WriteBatch(logEvents);

            // Assert
            _sqlBulkCopyWrapper.VerifySet(c => c.BulkCopyTimeout = sqlCommandTimeout, Times.Once);
        }

        private static List<LogEvent> CreateLogEvents()
        {
            var logEvents = new List<LogEvent>
            {
                TestLogEventHelper.CreateLogEvent(),
                TestLogEventHelper.CreateLogEvent()
            };
            return logEvents;
        }

        protected virtual void Dispose(bool disposing)
        {
            if (!_disposedValue)
            {
                _dataTable.Dispose();
                _sut?.Dispose();
                _disposedValue = true;
            }
        }

        public void Dispose()
        {
            Dispose(disposing: true);
            GC.SuppressFinalize(this);
        }
    }
}
