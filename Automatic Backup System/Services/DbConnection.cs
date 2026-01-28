using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.Text;

namespace Automatic_Backup_System.Services
{
    public class DbConnection
    {
        private static string connectionString = "Server=DESKTOP-12R4TTE\\SQLEXPRESS;Database=FileBackup;Trust Server Certificate=True; Trusted_Connection=True";


        public static SqlConnection GetConnection()
        {
            return new SqlConnection(connectionString);
        }
    }
}