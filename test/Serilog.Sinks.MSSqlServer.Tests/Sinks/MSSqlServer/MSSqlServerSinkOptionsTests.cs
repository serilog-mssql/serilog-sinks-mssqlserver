using System;
using Serilog.Sinks.MSSqlServer.Tests.TestUtils;
using Xunit;

namespace Serilog.Sinks.MSSqlServer.Tests
{
    [Trait(TestCategory.TraitName, TestCategory.Unit)]
    public class MSSqlServerSinkOptionsTests
    {
        [Fact]
        public void InitializesDefaultedPropertiesWithDefaultsWhenCalledWithoutParameters()
        {
            // Act
            var sut = new MSSqlServerSinkOptions();

            // Assert
            Assert.Equal(MSSqlServerSink.DefaultSchemaName, sut.SchemaName);
            Assert.Equal(MSSqlServerSink.DefaultBatchPostingLimit, sut.BatchPostingLimit);
            Assert.Equal(MSSqlServerSink.DefaultPeriod, sut.BatchPeriod);
            Assert.Equal(30, sut.SqlCommandTimeout);
        }

        [Fact]
        public void InitializesDefaultedPropertiesWithDefaultsWhenCalledWithParameters()
        {
            // Act
            var sut = new MSSqlServerSinkOptions("TestTableName", null, null, true, null);

            // Assert
            Assert.Equal(MSSqlServerSink.DefaultSchemaName, sut.SchemaName);
            Assert.Equal(MSSqlServerSink.DefaultBatchPostingLimit, sut.BatchPostingLimit);
            Assert.Equal(MSSqlServerSink.DefaultPeriod, sut.BatchPeriod);
            Assert.Equal(30, sut.SqlCommandTimeout);
        }

        [Fact]
        public void InitializesPropertiesWithParameterValues()
        {
            // Arrange
            const string tableName = "TestTableName";
            const int batchPostingLimit = 23;
            const string schemaName = "TestSchemaName";
            var batchPeriod = new TimeSpan(0, 3, 23);

            // Act
            var sut = new MSSqlServerSinkOptions(tableName, batchPostingLimit, batchPeriod, true, schemaName);

            // Assert
            Assert.Equal(tableName, sut.TableName);
            Assert.Equal(batchPostingLimit, sut.BatchPostingLimit);
            Assert.Equal(batchPeriod, sut.BatchPeriod);
            Assert.True(sut.AutoCreateSqlTable);
            Assert.Equal(schemaName, sut.SchemaName);
        }

        [Fact]
        public void SqlCommandTimeoutCanBeSetToCustomValue()
        {
            // Arrange
            var sut = new MSSqlServerSinkOptions();

            // Act
            sut.SqlCommandTimeout = 42;

            // Assert
            Assert.Equal(42, sut.SqlCommandTimeout);
        }

        [Fact]
        public void SqlCommandTimeoutCanBeSetToZeroForNoTimeout()
        {
            // Arrange
            var sut = new MSSqlServerSinkOptions();

            // Act
            sut.SqlCommandTimeout = 0;

            // Assert
            Assert.Equal(0, sut.SqlCommandTimeout);
        }

        [Fact]
        public void SettingNegativeSqlCommandTimeoutThrows()
        {
            // Arrange
            var sut = new MSSqlServerSinkOptions();

            // Act + assert
            Assert.Throws<ArgumentOutOfRangeException>(() => sut.SqlCommandTimeout = -1);
            Assert.Equal(30, sut.SqlCommandTimeout);
        }
    }
}
