using Microsoft.Data.SqlClient;
using System.Data;

namespace XDS.Reporting.API.Infrastructure.Data
{
    public class DapperContext
    {
        private readonly IConfiguration _config;
        public DapperContext(IConfiguration config) => _config = config;
        public IDbConnection CreateConnection()
            => new SqlConnection(_config.GetConnectionString("DefaultConnection"));

    }
}
