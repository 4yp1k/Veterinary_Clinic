using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using Veterinary_Clinic.Models;

namespace Veterinary_Clinic.Data
{
    public class VeterinarianRepository : IRepository<Veterinarian>
    {
        public List<Veterinarian> GetAll()
        {
            return GetVeterinarians(false);
        }

        public List<Veterinarian> GetActive()
        {
            return GetVeterinarians(true);
        }

        private List<Veterinarian> GetVeterinarians(bool activeOnly)
        {
            var list = new List<Veterinarian>();

            string sql = @"
                SELECT Id, FullName, Specialty, IsActive
                FROM dbo.Veterinarians " +
                (activeOnly ? "WHERE IsActive = 1 " : "") +
                "ORDER BY FullName";

            using (var cn = DBConnection.OpenConnection())
            using (var cmd = new SqlCommand(sql, cn))
            using (var reader = cmd.ExecuteReader())
            {
                while (reader.Read())
                {
                    list.Add(new Veterinarian
                    {
                        Id = reader.GetInt32(0),
                        FullName = reader.GetString(1),
                        Specialty = reader.GetString(2),
                        IsActive = reader.GetBoolean(3)
                    });
                }
            }

            return list;
        }

        public void Add(Veterinarian vet)
        {
            string sql = @"
                INSERT INTO dbo.Veterinarians
                    (FullName, Specialty, IsActive)
                VALUES (@name, @specialty, 1);

                SELECT CAST(SCOPE_IDENTITY() AS INT);";

            using (var cn = DBConnection.OpenConnection())
            using (var cmd = new SqlCommand(sql, cn))
            {
                cmd.Parameters.Add("@name", SqlDbType.NVarChar, 150)
                    .Value = vet.FullName;

                cmd.Parameters.Add("@specialty", SqlDbType.NVarChar, 100)
                    .Value = vet.Specialty;

                vet.Id = (int)cmd.ExecuteScalar();
                vet.IsActive = true;
            }
        }

        public void Update(Veterinarian vet)
        {
            string sql = @"
                UPDATE dbo.Veterinarians
                SET FullName = @name,
                    Specialty = @specialty
                WHERE Id = @id";

            using (var cn = DBConnection.OpenConnection())
            using (var cmd = new SqlCommand(sql, cn))
            {
                cmd.Parameters.AddWithValue("@id", vet.Id);

                cmd.Parameters.Add("@name", SqlDbType.NVarChar, 150)
                    .Value = vet.FullName;

                cmd.Parameters.Add("@specialty", SqlDbType.NVarChar, 100)
                    .Value = vet.Specialty;

                cmd.ExecuteNonQuery();
            }
        }

        public void Delete(int id)
        {
            string sql = @"
                UPDATE dbo.Veterinarians
                SET IsActive = 0
                WHERE Id = @id";

            using (var cn = DBConnection.OpenConnection())
            using (var cmd = new SqlCommand(sql, cn))
            {
                cmd.Parameters.AddWithValue("@id", id);
                cmd.ExecuteNonQuery();
            }
        }
    }
}
