using System;
using Microsoft.Data.SqlClient;
using Serilog.Core;

namespace Serilog.Sinks.MSSqlServer
{
    /// <summary>
    /// Provides MSSqlServerSink with configurable options.
    /// </summary>
    public class MSSqlServerSinkOptions
    {
        private int _sqlCommandTimeout;

        /// <summary>
        /// Initializes a new <see cref="MSSqlServerSinkOptions"/> instance with default values.
        /// </summary>
        public MSSqlServerSinkOptions()
        {
            SchemaName = MSSqlServerSink.DefaultSchemaName;
            BatchPostingLimit = MSSqlServerSink.DefaultBatchPostingLimit;
            BatchPeriod = MSSqlServerSink.DefaultPeriod;
            EagerlyEmitFirstEvent = true;
            UseSqlBulkCopy = true;
            SqlCommandTimeout = 30;
        }

        internal MSSqlServerSinkOptions(
            string tableName,
            int? batchPostingLimit,
            TimeSpan? batchPeriod,
            bool autoCreateSqlTable,
            string schemaName) : this()
        {
            TableName = tableName;
            BatchPostingLimit = batchPostingLimit ?? BatchPostingLimit;
            BatchPeriod = batchPeriod ?? BatchPeriod;
            AutoCreateSqlTable = autoCreateSqlTable;
            SchemaName = schemaName ?? SchemaName;
        }

        /// <summary>
        /// Name of the database table for writing the log events
        /// </summary>
        public string TableName { get; set; }

        /// <summary>
        /// Name of the database schema (default: "dbo")
        /// </summary>
        public string SchemaName { get; set; }

        /// <summary>
        /// Flag to automatically create the log events database if it does not exist (default: false)
        /// </summary>
        public bool AutoCreateSqlDatabase { get; set; }

        /// <summary>
        /// Flag to automatically create the log events table if it does not exist (default: false)
        /// </summary>
        public bool AutoCreateSqlTable { get; set; }

        /// <summary>
        /// Flag to make logging SQL commands take part in ambient transactions (default: false)
        /// </summary>
        public bool EnlistInTransaction { get; set; }

        /// <summary>
        /// Limits how many log events are written to the database per batch (default: 50)
        /// </summary>
        public int BatchPostingLimit { get; set; }

        /// <summary>
        /// Time span until a batch of log events is written to the database (default: 5 seconds)
        /// </summary>
        public TimeSpan BatchPeriod { get; set; }

        /// <summary>
        /// Flag to eagerly emit a batch containing the first received event (default: true)
        /// </summary>
        public bool EagerlyEmitFirstEvent { get; set; }

        /// <summary>
        /// A switch allowing the pass-through minimum level to be changed at runtime
        /// </summary>
        public LoggingLevelSwitch LevelSwitch { get; set; }

        /// <summary>
        /// Flag to use <see cref="Microsoft.Data.SqlClient.SqlBulkCopy"/> instead of individual INSERT statements (default: true)
        /// </summary>
        public bool UseSqlBulkCopy { get; set; }

        /// <summary>
        /// Timeout in seconds for the SQL commands issued by the sink and for <see cref="Microsoft.Data.SqlClient.SqlBulkCopy"/>
        /// operations (default: 30). The default matches the <see cref="Microsoft.Data.SqlClient.SqlCommand.CommandTimeout"/>
        /// and <see cref="Microsoft.Data.SqlClient.SqlBulkCopy.BulkCopyTimeout"/> defaults. A value of 0 means no timeout
        /// (wait indefinitely). Negative values are not allowed and throw an <see cref="ArgumentOutOfRangeException"/>.
        /// This setting applies to all SQL commands issued by the sink, including those used to automatically create the
        /// database and table, not only to commands that write log events.
        /// </summary>
        public int SqlCommandTimeout
        {
            get => _sqlCommandTimeout;
            set
            {
                if (value < 0)
                {
                    throw new ArgumentOutOfRangeException(nameof(value), value,
                        "SqlCommandTimeout must be zero or greater. Use 0 for no timeout.");
                }

                _sqlCommandTimeout = value;
            }
        }

        /// <summary>
        /// Supplies an extension point for customizing the underyling SqlConnection
        /// </summary>
        public Action<SqlConnection> ConnectionConfiguration { get; set; }
    }
}
