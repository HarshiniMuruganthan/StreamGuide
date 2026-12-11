using Microsoft.Data.SqlClient;

namespace StreamGuide.Util
{
    public static class DBConnection
    {
        public static SqlConnection GetConnection()
        {
            string connectionString = PropertyUtil.GetConnectionString();

            return new SqlConnection(connectionString);
        }
    }
}