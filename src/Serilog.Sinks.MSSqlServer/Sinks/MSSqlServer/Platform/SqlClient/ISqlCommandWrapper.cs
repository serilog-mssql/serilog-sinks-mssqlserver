using System;
using System.Threading.Tasks;

namespace Serilog.Sinks.MSSqlServer.Platform.SqlClient
{
    internal interface ISqlCommandWrapper : IDisposable
    {
        int CommandTimeout { get; set; }
        void AddParameter(string parameterName, object value);
        int ExecuteNonQuery();
        Task<int> ExecuteNonQueryAsync();
    }
}
