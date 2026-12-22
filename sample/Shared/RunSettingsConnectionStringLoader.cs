using System;
using System.Data.Common;
using System.IO;
using System.Linq;
using System.Xml.Linq;

namespace SampleSupport
{
    /// <summary>
    /// Loads the SQL Server connection string used by the runnable sample projects.
    /// </summary>
    internal static class RunSettingsConnectionStringLoader
    {
        private const string ConnectionStringVariable = "MSSQLSERVER_TEST_CONNECTION_STRING";
        private const string DefaultDatabase = "LogTest";

        /// <summary>
        /// Returns the SQL Server connection string from MSSQLSERVER_TEST_CONNECTION_STRING,
        /// or loads it from a local.runsettings file (including the test project's copy in this repo).
        /// If the resolved connection string does not specify a database, "LogTest" is added because
        /// the samples use that database name.
        /// </summary>
        public static string GetConnectionString(string fallback = null)
        {
            var connectionString = Environment.GetEnvironmentVariable(ConnectionStringVariable);
            if (!string.IsNullOrWhiteSpace(connectionString))
            {
                return EnsureDatabase(connectionString);
            }

            connectionString = ReadConnectionString();
            if (!string.IsNullOrWhiteSpace(connectionString))
            {
                return EnsureDatabase(connectionString);
            }

            return fallback;
        }

        private static string EnsureDatabase(string connectionString)
        {
            try
            {
                var builder = new DbConnectionStringBuilder { ConnectionString = connectionString };
                if (builder.ContainsKey("Initial Catalog") || builder.ContainsKey("Database") ||
                    builder.ContainsKey("AttachDBFilename"))
                {
                    return connectionString;
                }

                builder["Initial Catalog"] = DefaultDatabase;
                return builder.ConnectionString;
            }
            catch (ArgumentException)
            {
                return connectionString;
            }
        }

        private static string ReadConnectionString()
        {
            foreach (var directory in new[] { AppContext.BaseDirectory, Directory.GetCurrentDirectory() })
            {
                var current = new DirectoryInfo(directory);
                for (var i = 0; i < 8 && current != null; i++, current = current.Parent)
                {
                    var value = ReadFromDirectory(current.FullName);
                    if (!string.IsNullOrWhiteSpace(value))
                    {
                        return value;
                    }
                }
            }

            return null;
        }

        private static string ReadFromDirectory(string directory)
        {
            var directPath = Path.Combine(directory, "local.runsettings");
            var value = ReadConnectionString(directPath);
            if (!string.IsNullOrWhiteSpace(value))
            {
                return value;
            }

            // Reuse the test project's local.runsettings when running samples from this repo.
            return ReadConnectionString(Path.Combine(directory, "test", "Serilog.Sinks.MSSqlServer.Tests", "local.runsettings"));
        }

        private static string ReadConnectionString(string runSettingsPath)
        {
            if (!File.Exists(runSettingsPath))
            {
                return null;
            }

            var document = XDocument.Load(runSettingsPath);
            return document
                .Descendants(ConnectionStringVariable)
                .Select(element => element.Value)
                .FirstOrDefault(value => !string.IsNullOrWhiteSpace(value));
        }
    }
}
