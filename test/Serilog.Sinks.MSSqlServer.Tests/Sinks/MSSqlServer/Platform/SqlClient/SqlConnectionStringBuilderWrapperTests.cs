using Microsoft.Data.SqlClient;
using Xunit;
using Serilog.Sinks.MSSqlServer.Platform.SqlClient;
using Serilog.Sinks.MSSqlServer.Tests.TestUtils;

namespace Serilog.Sinks.MSSqlServer.Tests.Platform.SqlClient
{
    [Trait(TestCategory.TraitName, TestCategory.Unit)]
    public class SqlConnectionStringBuilderWrapperTests
    {
        [Fact]
        public void ChangeEnlistFalseToTrueIfEnlistPropertyIsSetToTrue()
        {
            // Arrange + act
            var sut = new SqlConnectionStringBuilderWrapper(DatabaseFixture.LogEventsConnectionString + ";Enlist=False", true);

            // Assert
            Assert.Equal(CreateExpectedConnectionString(enlist: true), sut.ConnectionString);
        }

        [Fact]
        public void ChangeEnlistTrueToFalseIfEnlistPropertyIsSetToFalse()
        {
            // Arrange + act
            var sut = new SqlConnectionStringBuilderWrapper(DatabaseFixture.LogEventsConnectionString + ";Enlist=True", false);

            // Assert
            Assert.Equal(CreateExpectedConnectionString(enlist: false), sut.ConnectionString);
        }

        [Fact]
        public void AddsEnlistFalseIfEnlistPropertySetToFalse()
        {
            // Arrange + act
            var sut = new SqlConnectionStringBuilderWrapper(DatabaseFixture.LogEventsConnectionString, false);

            // Assert
            Assert.Equal(CreateExpectedConnectionString(enlist: false), sut.ConnectionString);
        }

        [Fact]
        public void AddsEnlistTrueIfEnlistPropertySetToTrue()
        {
            // Arrange + act
            var sut = new SqlConnectionStringBuilderWrapper(DatabaseFixture.LogEventsConnectionString, true);

            // Assert
            Assert.Equal(CreateExpectedConnectionString(enlist: true), sut.ConnectionString);
        }

        [Fact]
        public void DoesNotDuplicateEnlistIfEnlistFalseIsPresentAndEnlistPropertySetToFalse()
        {
            // Arrange + act
            var sut = new SqlConnectionStringBuilderWrapper("Enlist = false ; " + DatabaseFixture.LogEventsConnectionString, false);

            // Assert
            Assert.Equal(CreateExpectedConnectionString(enlist: false), sut.ConnectionString);
        }

        private static string CreateExpectedConnectionString(bool enlist)
        {
            // Build the expected string with the same builder the SUT uses so the
            // assertion does not depend on keyword ordering of the connection string.
            return new SqlConnectionStringBuilder(DatabaseFixture.LogEventsConnectionString)
            {
                Enlist = enlist
            }.ConnectionString;
        }
    }
}
