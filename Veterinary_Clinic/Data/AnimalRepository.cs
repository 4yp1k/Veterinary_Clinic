using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using Veterinary_Clinic.Models;

namespace Veterinary_Clinic.Data
{
    public class AnimalRepository : IRepository<Animal>
    {
        public List<Animal> GetAll()
        {
            var animals = new List<Animal>();

            string sql = @"
                SELECT
                    a.Id, a.Name, a.Species, a.Age,
                    o.Id, o.FullName, o.Phone, o.Address
                FROM dbo.Animals a
                INNER JOIN dbo.Owners o
                    ON o.Id = a.OwnerId
                ORDER BY a.Name";

            using (var cn = DBConnection.OpenConnection())
            using (var cmd = new SqlCommand(sql, cn))
            using (var reader = cmd.ExecuteReader())
            {
                while (reader.Read())
                {
                    animals.Add(new Animal
                    {
                        Id = reader.GetInt32(0),
                        Name = reader.GetString(1),
                        Species = reader.GetString(2),
                        Age = reader.GetDateTime(3),

                        Owner = new Owner
                        {
                            Id = reader.GetInt32(4),
                            FullName = reader.GetString(5),
                            Phone = reader.GetString(6),
                            Address = reader.IsDBNull(7)
                                ? null : reader.GetString(7)
                        }
                    });
                }
            }

            return animals;
        }

        public void Add(Animal animal)
        {
            if (animal.Owner == null)
                throw new ArgumentException("Не указан владелец животного");

            string sql = @"
                INSERT INTO dbo.Animals
                    (Name, Species, Age, OwnerId)
                VALUES
                    (@name, @species, @age, @owner);
                SELECT CAST(SCOPE_IDENTITY() AS INT);";

            using (var cn = DBConnection.OpenConnection())
            using (var cmd = new SqlCommand(sql, cn))
            {
                AddParameters(cmd, animal);

                animal.Id = (int)cmd.ExecuteScalar();
            }
        }

        public void Update(Animal animal)
        {
            if (animal.Owner == null)
                throw new ArgumentException("Не указан владелец животного");

            string sql = @"
                UPDATE dbo.Animals
                SET Name = @name,
                    Species = @species,
                    Age = @age,
                    OwnerId = @owner
                WHERE Id = @id";

            using (var cn = DBConnection.OpenConnection())
            using (var cmd = new SqlCommand(sql, cn))
            {
                AddParameters(cmd, animal);
                cmd.Parameters.AddWithValue("@id", animal.Id);

                cmd.ExecuteNonQuery();
            }
        }

        private void AddParameters(SqlCommand cmd, Animal animal)
        {
            cmd.Parameters.Add("@name", SqlDbType.NVarChar, 100)
                .Value = animal.Name;

            cmd.Parameters.Add("@species", SqlDbType.NVarChar, 80)
                .Value = animal.Species;

            cmd.Parameters.Add("@age", SqlDbType.Date)
                .Value = animal.Age.Date;

            cmd.Parameters.AddWithValue("@owner", animal.Owner.Id);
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
                        WHERE a.AnimalId = @id;

                        DELETE FROM dbo.Appointments
                        WHERE AnimalId = @id;

                        DELETE FROM dbo.Animals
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