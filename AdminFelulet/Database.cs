using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using MySql.Data.MySqlClient;

namespace AdminFelulet
{
    internal class Database
    {
        private static string connectionString = "server=localhost;database=bookclubbackend;uid=root;pwd=;";

        public static MySqlConnection GetConnection()
        {
            try
            {
                var connection = new MySqlConnection(connectionString);
                connection.Open();
                return connection;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Sikertelen adatbázis kapcsolat!\n" + ex.Message);
                throw ex;
            }
        }
    }
}
