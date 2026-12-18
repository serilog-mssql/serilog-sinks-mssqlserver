using System;
using Microsoft.Data.SqlClient;
using Xunit;
using Serilog.Sinks.MSSqlServer.Tests.TestUtils;
using Serilog.Sinks.MSSqlServer.Platform.SqlClient;

namespace Serilog.Sinks.MSSqlServer.Tests.Platform.SqlClient
{
    [Trait(TestCategory.TraitName, TestCategory.Unit)]
    public class SqlCommandWrapperTests
    {
        [Fact]
        public void InitializeThrowsIfSqlCommandIsNull()
        {
            // Arrange + act
            Assert.Throws<ArgumentNullException>(() => new SqlCommandWrapper(null));
        }

        [Fact]
        public void CommandTimeoutMapsToUnderlyingSqlCommand()
        {
            // Arrange
            using (var sqlConnection = new SqlConnection())
            {
                using (var sqlCommand = new SqlCommand("SELECT * FROM Table", sqlConnection))
                {
                    using (var sut = new SqlCommandWrapper(sqlCommand))
                    {
                        // Act
                        sut.CommandTimeout = 42;

                        // Assert
                        Assert.Equal(42, sqlCommand.CommandTimeout);
                        Assert.Equal(42, sut.CommandTimeout);
                    }
                }
            }
        }

        [Fact]
        public void AddParameterDoesNotThrow()
        {
            // Arrange
            using (var sqlConnection = new SqlConnection())
            {
                using (var sqlCommand = new SqlCommand("SELECT * FROM Table WHERE Id = @Parameter", sqlConnection))
                {
                    using (var sut = new SqlCommandWrapper(sqlCommand))
                    {
                        // Act (should not throw)
                        sut.AddParameter("Parameter", "Value");
                    }
                }
            }
        }
    }
}
