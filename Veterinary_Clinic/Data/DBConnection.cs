using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data.SqlClient;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Veterinary_Clinic.Data
{
    public static class DBConnection
    {
        public static string ConnectionString
        {
            get
            {
                var settings =
                    ConfigurationManager.ConnectionStrings["VetClinicDB"];

                if (settings == null)
                {
                    throw new ConfigurationErrorsException(
                        "Не найдена строка подключения VetClinicDB");
                }

                return settings.ConnectionString;
            }
        }

        public static SqlConnection OpenConnection()
        {
            SqlConnection connection =
                new SqlConnection(ConnectionString);

            connection.Open();

            return connection;
        }

        public static void CloseConnection()
        {

        }
    }
}
