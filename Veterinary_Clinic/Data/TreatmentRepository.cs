using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using Veterinary_Clinic.Models;

namespace Veterinary_Clinic.Data
{
    public class TreatmentRepository : IRepository<Treatment>
    {
        private const string SelectSql = @"
            SELECT
                t.Id, t.AppointmentId,
                t.Diagnosis, t.TreatmentPlan,
                t.DateCreated, t.Cost,

                a.VisitDate, a.Complaint,

                an.Id, an.Name, an.Species, an.Age,

                o.Id, o.FullName, o.Phone, o.Address,

                v.Id, v.FullName, v.Specialty, v.IsActive

            FROM dbo.Treatments t

            JOIN dbo.Appointments a
                ON a.Id = t.AppointmentId

            JOIN dbo.Animals an
                ON an.Id = a.AnimalId

            JOIN dbo.Owners o
                ON o.Id = an.OwnerId

            JOIN dbo.Veterinarians v
                ON v.Id = a.VeterinarianId";

        public List<Treatment> GetAll()
        {
            var list = new List<Treatment>();

            using (var cn = DBConnection.OpenConnection())
            using (var cmd = new SqlCommand(
                SelectSql + " ORDER BY t.DateCreated DESC", cn))
            using (var reader = cmd.ExecuteReader())
            {
                while (reader.Read())
                    list.Add(Map(reader));
            }

            return list;
        }

        private static Treatment Map(SqlDataReader r)
        {
            var appointment = new Appointment
            {
                Id = r.GetInt32(1),
                VisitDate = r.GetDateTime(6),
                Complaint = r.IsDBNull(7) ? null : r.GetString(7),

                Animal = new Animal
                {
                    Id = r.GetInt32(8),
                    Name = r.GetString(9),
                    Species = r.GetString(10),
                    Age = r.GetDateTime(11),

                    Owner = new Owner
                    {
                        Id = r.GetInt32(12),
                        FullName = r.GetString(13),
                        Phone = r.GetString(14),
                        Address = r.IsDBNull(15)
                            ? null : r.GetString(15)
                    }
                },

                Doctor = new Veterinarian
                {
                    Id = r.GetInt32(16),
                    FullName = r.GetString(17),
                    Specialty = r.GetString(18),
                    IsActive = r.GetBoolean(19)
                }
            };

            return new Treatment
            {
                Id = r.GetInt32(0),
                Appointment = appointment,
                Diagnosis = r.GetString(2),
                TreatmentPlan = r.GetString(3),
                DateCreated = r.GetDateTime(4),
                Cost = Convert.ToInt32(r.GetDecimal(5))
            };
        }

        public void Add(Treatment treatment)
        {
            Validate(treatment);

            string sql = @"
                INSERT INTO dbo.Treatments
                    (AppointmentId, Diagnosis, TreatmentPlan, Cost)
                VALUES
                    (@appointment, @diagnosis, @plan, @cost);

                SELECT CAST(SCOPE_IDENTITY() AS INT);";

            using (var cn = DBConnection.OpenConnection())
            using (var cmd = new SqlCommand(sql, cn))
            {
                AddParameters(cmd, treatment);

                treatment.Id = (int)cmd.ExecuteScalar();
                treatment.DateCreated = DateTime.Now;
            }
        }

        public void Update(Treatment treatment)
        {
            Validate(treatment);

            string sql = @"
                UPDATE dbo.Treatments
                SET AppointmentId = @appointment,
                    Diagnosis = @diagnosis,
                    TreatmentPlan = @plan,
                    Cost = @cost
                WHERE Id = @id";

            using (var cn = DBConnection.OpenConnection())
            using (var cmd = new SqlCommand(sql, cn))
            {
                AddParameters(cmd, treatment);
                cmd.Parameters.AddWithValue("@id", treatment.Id);

                cmd.ExecuteNonQuery();
            }
        }

        private static void Validate(Treatment t)
        {
            if (t.Appointment == null)
                throw new ArgumentException("Не выбран приём");

            if (t.Cost < 0)
                throw new ArgumentException("Стоимость не может быть отрицательной");
        }

        private static void AddParameters(
            SqlCommand cmd, Treatment t)
        {
            cmd.Parameters.AddWithValue(
                "@appointment", t.Appointment.Id);

            cmd.Parameters.Add("@diagnosis", SqlDbType.NVarChar, 300)
                .Value = t.Diagnosis;

            cmd.Parameters.Add("@plan", SqlDbType.NVarChar, 1000)
                .Value = t.TreatmentPlan;

            var cost = cmd.Parameters.Add("@cost", SqlDbType.Decimal);
            cost.Precision = 10;
            cost.Scale = 2;
            cost.Value = (decimal)t.Cost;
        }

        public void Delete(int id)
        {
            using (var cn = DBConnection.OpenConnection())
            using (var cmd = new SqlCommand(
                "DELETE FROM dbo.Treatments WHERE Id = @id", cn))
            {
                cmd.Parameters.AddWithValue("@id", id);
                cmd.ExecuteNonQuery();
            }
        }
    }
}
