using System;
using Microsoft.Data.SqlClient;
using Moq;
using Serilog.Sinks.MSSqlServer.Platform;
using Serilog.Sinks.MSSqlServer.Platform.SqlClient;
using Serilog.Sinks.MSSqlServer.Tests.TestUtils;
using Xunit;

namespace Serilog.Sinks.MSSqlServer.Tests.Platform
{
    [Trait(TestCategory.TraitName, TestCategory.Unit)]
    public class SqlCommandFactoryTests
    {
        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(30)]
        [InlineData(42)]
        public void CreateCommandAppliesSqlCommandTimeout(int sqlCommandTimeout)
        {
            // Arrange
            var sqlConnectionWrapperMock = new Mock<ISqlConnectionWrapper>();
            using (var sqlConnection = new SqlConnection())
            {
                sqlConnectionWrapperMock.Setup(c => c.SqlConnection).Returns(sqlConnection);
                var sut = new SqlCommandFactory(sqlCommandTimeout);

                // Act
                using (var command = sut.CreateCommand("SELECT 1", sqlConnectionWrapperMock.Object))
                {
                    // Assert
                    Assert.Equal(sqlCommandTimeout, command.CommandTimeout);
                }
            }
        }

        [Fact]
        public void InitializeWithNegativeSqlCommandTimeoutThrows()
        {
            // Act + assert
            Assert.Throws<ArgumentOutOfRangeException>(() => new SqlCommandFactory(-1));
        }
    }
}
