using System;
using Serilog.Sinks.MSSqlServer.Platform;
using Serilog.Sinks.MSSqlServer.Tests.TestUtils;
using Xunit;

namespace Serilog.Sinks.MSSqlServer.Tests.Platform
{
    [Trait(TestCategory.TraitName, TestCategory.Unit)]
    public class SqlCreateDatabaseWriterTests
    {
        [Fact]
        public void GetSqlWritesCorrectCommand()
        {
            // Arrange
            const string databaseName = "LogDatabase";
            const string expectedResult = "IF NOT EXISTS (SELECT name FROM sys.databases WHERE name = 'LogDatabase')\r\nBEGIN\r\nCREATE DATABASE [LogDatabase]\r\nEND\r\n";
            var sut = new SqlCreateDatabaseWriter(databaseName);

            // Act
            var result = sut.GetSql();

            // Assert
            Assert.Equal(WithPlatformLineEndings(expectedResult), result);
        }

        [Fact]
        public void GetSqlWritesCorrectCommandForDatabaseNameWithSpaces()
        {
            // Arrange
            const string databaseName = "Log Data Base";
            const string expectedResult = "IF NOT EXISTS (SELECT name FROM sys.databases WHERE name = 'Log Data Base')\r\nBEGIN\r\nCREATE DATABASE [Log Data Base]\r\nEND\r\n";
            var sut = new SqlCreateDatabaseWriter(databaseName);

            // Act
            var result = sut.GetSql();

            // Assert
            Assert.Equal(WithPlatformLineEndings(expectedResult), result);
        }

        private static string WithPlatformLineEndings(string value)
        {
            // The expected SQL strings use Windows line endings; the writer uses
            // Environment.NewLine which differs on macOS and Linux.
            return value.Replace("\r\n", "\n").Replace("\n", Environment.NewLine);
        }
    }
}
