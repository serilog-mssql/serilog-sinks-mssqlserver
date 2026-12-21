using System;
using Microsoft.Data.SqlClient;
using Serilog.Sinks.MSSqlServer.Platform.SqlClient;

namespace Serilog.Sinks.MSSqlServer.Platform
{
    internal class SqlCommandFactory : ISqlCommandFactory
    {
        private readonly int _sqlCommandTimeout;

        public SqlCommandFactory(int sqlCommandTimeout)
        {
            if (sqlCommandTimeout < 0) throw new ArgumentOutOfRangeException(nameof(sqlCommandTimeout));
            _sqlCommandTimeout = sqlCommandTimeout;
        }

        public ISqlCommandWrapper CreateCommand(string cmdText, ISqlConnectionWrapper sqlConnection)
        {
            var sqlCommand = new SqlCommand(cmdText, sqlConnection.SqlConnection);
            var sqlCommandWrapper = new SqlCommandWrapper(sqlCommand);
            sqlCommandWrapper.CommandTimeout = _sqlCommandTimeout;
            return sqlCommandWrapper;
        }
    }
}
