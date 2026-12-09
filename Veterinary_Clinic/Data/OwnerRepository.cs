using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using Veterinary_Clinic.Models;

namespace Veterinary_Clinic.Data
{
    public class OwnerRepository : IRepository<Owner>
    {
        public List<Owner> GetAll()
        {
            var owners = new List<Owner>();

            using (var cn = DBConnection.OpenConnection())
            using (var cmd = new SqlCommand(
                "SELECT Id, FullName, Phone, Address " +
                "FROM dbo.Owners ORDER BY FullName", cn))
            using (var reader = cmd.ExecuteReader())
            {
                while (reader.Read())
                {
                    owners.Add(new Owner
                    {
                        Id = reader.GetInt32(0),
                        FullName = reader.GetString(1),
                        Phone = reader.GetString(2),
                        Address = reader.IsDBNull(3)
                            ? null : reader.GetString(3)
                    });
                }
            }

            return owners;
        }

        public void Add(Owner owner)
        {
            using (var cn = DBConnection.OpenConnection())
            using (var cmd = new SqlCommand(
                @"INSERT INTO dbo.Owners
                  (FullName, Phone, Address)
                  VALUES (@name, @phone, @address);
                  SELECT CAST(SCOPE_IDENTITY() AS INT);", cn))
            {
                cmd.Parameters.Add("@name", SqlDbType.NVarChar, 150)
                    .Value = owner.FullName;

                cmd.Parameters.Add("@phone", SqlDbType.NVarChar, 20)
                    .Value = owner.Phone;

                cmd.Parameters.Add("@address", SqlDbType.NVarChar, 250)
                    .Value = (object)owner.Address ?? System.DBNull.Value;

                owner.Id = (int)cmd.ExecuteScalar();
            }
        }

        public void Update(Owner owner)
        {
            using (var cn = DBConnection.OpenConnection())
            using (var cmd = new SqlCommand(
                @"UPDATE dbo.Owners
                  SET FullName = @name,
                      Phone = @phone,
                      Address = @address
                  WHERE Id = @id", cn))
            {
                cmd.Parameters.AddWithValue("@id", owner.Id);

                cmd.Parameters.Add("@name", SqlDbType.NVarChar, 150)
                    .Value = owner.FullName;

                cmd.Parameters.Add("@phone", SqlDbType.NVarChar, 20)
                    .Value = owner.Phone;

                cmd.Parameters.Add("@address", SqlDbType.NVarChar, 250)
                    .Value = (object)owner.Address ?? System.DBNull.Value;

                cmd.ExecuteNonQuery();
            }
        }

        public void Delete(int id)
        {
            using (var cn = DBConnection.OpenConnection())
            using (var tx = cn.BeginTransaction())
            {
                try
                {
                    string sql = @"
                        DELETE t
                        FROM dbo.Treatments t
                        JOIN dbo.Appointments a
                            ON a.Id = t.AppointmentId
                        JOIN dbo.Animals an
                            ON an.Id = a.AnimalId
                        WHERE an.OwnerId = @id;

                        DELETE a
                        FROM dbo.Appointments a
                        JOIN dbo.Animals an
                            ON an.Id = a.AnimalId
                        WHERE an.OwnerId = @id;

                        DELETE FROM dbo.Animals
                        WHERE OwnerId = @id;

                        DELETE FROM dbo.Owners
                        WHERE Id = @id;";

                    using (var cmd = new SqlCommand(sql, cn, tx))
                    {
                        cmd.Parameters.AddWithValue("@id", id);
                        cmd.ExecuteNonQuery();
                    }

                    tx.Commit();
                }
                catch
                {
                    tx.Rollback();
                    throw;
                }
            }
        }
    }
}