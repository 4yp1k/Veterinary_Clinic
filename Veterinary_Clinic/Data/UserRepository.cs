using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using Veterinary_Clinic.Models;

namespace Veterinary_Clinic.Data
{
    public class UserRepository
    {
        public List<User> GetAll()
        {
            var users = new List<User>();

            using (var cn = DBConnection.OpenConnection())
            using (var cmd = new SqlCommand(
                @"SELECT Id, Username, [Password], [Role]
                  FROM dbo.Users", cn))
            using (var reader = cmd.ExecuteReader())
            {
                while (reader.Read())
                {
                    users.Add(new User
                    {
                        Id = reader.GetInt32(0),
                        Username = reader.GetString(1),
                        Password = reader.GetString(2),
                        Role = ParseRole(reader.GetString(3))
                    });
                }
            }

            return users;
        }

        public User Authenticate(string username, string password)
        {
            string sql = @"
                SELECT Id, Username, [Password], [Role]
                FROM dbo.Users
                WHERE Username = @username
                  AND [Password] = @password";

            using (var cn = DBConnection.OpenConnection())
            using (var cmd = new SqlCommand(sql, cn))
            {
                cmd.Parameters.AddWithValue("@username", username);
                cmd.Parameters.AddWithValue("@password", password);

                using (var reader = cmd.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        return new User
                        {
                            Id = reader.GetInt32(0),
                            Username = reader.GetString(1),
                            Password = reader.GetString(2),
                            Role = ParseRole(reader.GetString(3))
                        };
                    }
                }
            }

            return null;
        }

        private static UserRole ParseRole(string role)
        {
            return string.Equals(
                role, "Admin",
                StringComparison.OrdinalIgnoreCase)
                ? UserRole.Admin
                : UserRole.Doctor;
        }

        public void Add(User user)
        {
            string sql = @"
                INSERT INTO dbo.Users
                    (Username, [Password], [Role])
                VALUES
                    (@username, @password, @role);

                SELECT CAST(SCOPE_IDENTITY() AS INT);";

            using (var cn = DBConnection.OpenConnection())
            using (var cmd = new SqlCommand(sql, cn))
            {
                cmd.Parameters.AddWithValue("@username", user.Username);
                cmd.Parameters.AddWithValue("@password", user.Password);

                cmd.Parameters.AddWithValue(
                    "@role",
                    user.Role == UserRole.Admin ? "Admin" : "Doctor");

                user.Id = (int)cmd.ExecuteScalar();
            }
        }
    }
}
