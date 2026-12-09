using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using Veterinary_Clinic.Models;

namespace Veterinary_Clinic.Data
{
    public class AppointmentRepository : IRepository<Appointment>
    {
        private const string SelectSql = @"
            SELECT
                a.Id, a.VisitDate, a.Complaint,
                an.Id, an.Name, an.Species, an.Age,
                o.Id, o.FullName, o.Phone, o.Address,
                v.Id, v.FullName, v.Specialty, v.IsActive
            FROM dbo.Appointments a
            JOIN dbo.Animals an ON an.Id = a.AnimalId
            JOIN dbo.Owners o ON o.Id = an.OwnerId
            JOIN dbo.Veterinarians v ON v.Id = a.VeterinarianId";

        public List<Appointment> GetAll()
        {
            var list = new List<Appointment>();

            using (var cn = DBConnection.OpenConnection())
            using (var cmd = new SqlCommand(
                SelectSql + " ORDER BY a.VisitDate DESC", cn))
            using (var reader = cmd.ExecuteReader())
            {
                while (reader.Read())
                    list.Add(Map(reader));
            }

            return list;
        }

        private static Appointment Map(SqlDataReader r)
        {
            return new Appointment
            {
                Id = r.GetInt32(0),
                VisitDate = r.GetDateTime(1),
                Complaint = r.IsDBNull(2) ? null : r.GetString(2),

                Animal = new Animal
                {
                    Id = r.GetInt32(3),
                    Name = r.GetString(4),
                    Species = r.GetString(5),
                    Age = r.GetDateTime(6),

                    Owner = new Owner
                    {
                        Id = r.GetInt32(7),
                        FullName = r.GetString(8),
                        Phone = r.GetString(9),
                        Address = r.IsDBNull(10)
                            ? null : r.GetString(10)
                    }
                },

                Doctor = new Veterinarian
                {
                    Id = r.GetInt32(11),
                    FullName = r.GetString(12),
                    Specialty = r.GetString(13),
                    IsActive = r.GetBoolean(14)
                }
            };
        }

        public void Add(Appointment appointment)
        {
            Validate(appointment);

            string sql = @"
                INSERT INTO dbo.Appointments
                    (AnimalId, VeterinarianId, VisitDate, Complaint)
                VALUES
                    (@animal, @vet, @date, @complaint);

                SELECT CAST(SCOPE_IDENTITY() AS INT);";

            using (var cn = DBConnection.OpenConnection())
            using (var cmd = new SqlCommand(sql, cn))
            {
                AddParameters(cmd, appointment);

                appointment.Id = (int)cmd.ExecuteScalar();
            }
        }

        public void Update(Appointment appointment)
        {
            Validate(appointment);

            string sql = @"
                UPDATE dbo.Appointments
                SET AnimalId = @animal,
                    VeterinarianId = @vet,
                    VisitDate = @date,
                    Complaint = @complaint
                WHERE Id = @id";

            using (var cn = DBConnection.OpenConnection())
            using (var cmd = new SqlCommand(sql, cn))
            {
                AddParameters(cmd, appointment);
                cmd.Parameters.AddWithValue("@id", appointment.Id);

                cmd.ExecuteNonQuery();
            }
        }

        private static void Validate(Appointment a)
        {
            if (a.Animal == null || a.Doctor == null)
                throw new ArgumentException(
                    "Необходимо выбрать животное и ветеринара");
        }

        private static void AddParameters(
            SqlCommand cmd, Appointment a)
        {
            cmd.Parameters.AddWithValue("@animal", a.Animal.Id);
            cmd.Parameters.AddWithValue("@vet", a.Doctor.Id);

            cmd.Parameters.Add("@date", SqlDbType.DateTime2)
                .Value = a.VisitDate;

            cmd.Parameters.Add("@complaint", SqlDbType.NVarChar, 500)
                .Value = (object)a.Complaint ?? DBNull.Value;
        }

        public void Delete(int id)
        {
            using (var cn = DBConnection.OpenConnection())
            using (var tx = cn.BeginTransaction())
            {
                try
                {
                    string sql = @"
                        DELETE FROM dbo.Treatments
                        WHERE AppointmentId = @id;

                        DELETE FROM dbo.Appointments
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