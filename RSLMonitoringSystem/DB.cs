using System.Configuration;
using System.Data.SqlClient;

namespace RSLMonitoringSystem
{
    public static class DB
    {
        public static string ConnStr => ConfigurationManager.ConnectionStrings["MonitoringDB"].ConnectionString;

        public static SqlConnection Open()
        {
            var con = new SqlConnection(ConnStr);
            con.Open();
            return con;
        }
    }
}