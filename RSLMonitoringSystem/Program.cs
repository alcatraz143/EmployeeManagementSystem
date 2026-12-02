using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Data;
using System.Data.SqlClient;

namespace RSLMonitoringSystem
{
    internal static class Program
    {
        /// <summary>
        /// The main entry point for the application.
        /// </summary>
        [STAThread]
        static void Main()
        {
            //MigratePasswordsOnce();     // TEMPORARY

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new Form1());
            //Application.Run(new Registration());
            //Application.Run(new EmployeeList());
            //Application.Run(new Main());
            //Application.Run(new Department());
            //Application.Run(new LeaveManagement());
            //Application.Run(new Announcement());
            //Application.Run(new EmployeePoints());
        }

        // TEMPORARY: run once to hash the existing passwords, then delete this method
        //static void MigratePasswordsOnce()
        //{
        //    using (SqlConnection con = DB.Open())
        //    {
        //        DataTable dt = new DataTable();
        //        new SqlDataAdapter("SELECT Username, Password FROM logintab WHERE PasswordHash IS NULL", con).Fill(dt);

        //        foreach (DataRow row in dt.Rows)
        //        {
        //            SqlCommand cmd = new SqlCommand(
        //                "UPDATE logintab SET PasswordHash = @hash WHERE Username = @user", con);
        //            cmd.Parameters.AddWithValue("@hash", PasswordHasher.Hash(row["Password"].ToString().Trim()));
        //            cmd.Parameters.AddWithValue("@user", row["Username"].ToString());
        //            cmd.ExecuteNonQuery();
        //        }
        //    }
        //}

    }  
}
