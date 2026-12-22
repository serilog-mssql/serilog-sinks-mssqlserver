using System;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using SampleSupport;
using Serilog;

namespace WorkerServiceDemo
{
    public static class Program
    {
        public static void Main(string[] args)
        {
            //Serilog.Debugging.SelfLog.Enable(Console.Error);
            ApplyConnectionStringFromRunSettings();
            CreateHostBuilder(args).Build().Run();
        }

        public static IHostBuilder CreateHostBuilder(string[] args) =>
            Host.CreateDefaultBuilder(args)
                .ConfigureServices((_, services) =>
                {
                    services.AddHostedService<Worker>();
                })
                .UseSerilog((hostingContext, loggerConfiguration) =>
                {
                    loggerConfiguration.ReadFrom.Configuration(hostingContext.Configuration);
                });

        /// <summary>
        /// Configures the sample to use the same SQL Server connection as the integration tests.
        /// It reads MSSQLSERVER_TEST_CONNECTION_STRING (or the value from a local.runsettings file)
        /// and exposes it via environment-variable config keys. Because Host.CreateDefaultBuilder()
        /// loads environment variables, these keys override Serilog's connectionString args from
        /// appsettings.json without changing the sample's configuration structure.
        /// </summary>
        private static void ApplyConnectionStringFromRunSettings()
        {
            var connectionString = RunSettingsConnectionStringLoader.GetConnectionString();
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                return;
            }

            // Env var names map to config paths: "__" == ":" (Serilog:WriteTo:0:Args:connectionString).
            Environment.SetEnvironmentVariable("Serilog__WriteTo__0__Args__connectionString", connectionString);
            Environment.SetEnvironmentVariable("Serilog__AuditTo__0__Args__connectionString", connectionString);
        }
    }
}
