using System;
using Microsoft.Data.SqlClient;
using Xunit;
using Serilog.Sinks.MSSqlServer.Platform.SqlClient;
using Serilog.Sinks.MSSqlServer.Tests.TestUtils;

namespace Serilog.Sinks.MSSqlServer.Tests.Platform.SqlClient
{
    [Trait(TestCategory.TraitName, TestCategory.Unit)]
    public class SqlBulkCopyWrapperTests
    {
        [Fact]
        public void InitializeThrowsIfSqlBulkCopyIsNull()
        {
            Assert.Throws<ArgumentNullException>(() => new SqlBulkCopyWrapper(null));
        }

        [Fact]
        public void BulkCopyTimeoutMapsToUnderlyingSqlBulkCopy()
        {
            // Arrange
            using (var connection = new SqlConnection())
            {
                using (var sqlBulkCopy = new SqlBulkCopy(connection))
                {
                    using (var sut = new SqlBulkCopyWrapper(sqlBulkCopy))
                    {
                        // Act
                        sut.BulkCopyTimeout = 42;

                        // Assert
                        Assert.Equal(42, sqlBulkCopy.BulkCopyTimeout);
                        Assert.Equal(42, sut.BulkCopyTimeout);
                    }
                }
            }
        }

        [Fact]
        public void AddSqlBulkCopyColumnMappingDoesNotThrow()
        {
            // Arrange
            using (var connection = new SqlConnection())
            {
                using (var sqlBulkCopy = new SqlBulkCopy(connection))
                {
                    using (var sut = new SqlBulkCopyWrapper(sqlBulkCopy))
                    {
                        // Act (should not throw)
                        sut.AddSqlBulkCopyColumnMapping("Column", "Column");
                    }
                }
            }
        }
    }
}
