using System;
using System.Data;
using System.Data.OleDb;

using LEGYAS.Data;

namespace LEGYAS.Updates
{
    public static class UpdatesDb
    {
        public static void EnsureTables()
        {
            // Access no soporta IF NOT EXISTS: intentamos crear y si falla (ya existe) ignoramos.
            using (var con = new OleDbConnection(DbSession.CurrentConnectionString))
            {
                con.Open();

                var sql = @"
CREATE TABLE SYS_Updates (
    Id AUTOINCREMENT PRIMARY KEY,
    RegisteredAt DATETIME,
    Type TEXT(50),
    DisplayName TEXT(255),
    DetectedVersion TEXT(255),
    FolderPath TEXT(255),
    ManifestPath TEXT(255)
)";
                try
                {
                    using (var cmd = new OleDbCommand(sql, con))
                        cmd.ExecuteNonQuery();
                }
                catch
                {
                    // tabla ya existe
                }
            }
        }

        public static void Insert(UpdatePackageInfo info, UpdateRegisterResult reg)
        {
            if (info == null) throw new ArgumentNullException(nameof(info));
            if (reg == null) throw new ArgumentNullException(nameof(reg));

            EnsureTables();

            using (var con = new OleDbConnection(DbSession.CurrentConnectionString))
            {
                con.Open();
                using (var cmd = con.CreateCommand())
                {
                    cmd.CommandText =
                        "INSERT INTO SYS_Updates (RegisteredAt, Type, DisplayName, DetectedVersion, FolderPath, ManifestPath) " +
                        "VALUES (?, ?, ?, ?, ?, ?)";

                    cmd.Parameters.AddWithValue("@p1", DateTime.Now);
                    cmd.Parameters.AddWithValue("@p2", info.Type.ToString());
                    cmd.Parameters.AddWithValue("@p3", info.DisplayName ?? "");
                    cmd.Parameters.AddWithValue("@p4", info.DetectedVersion ?? "");
                    cmd.Parameters.AddWithValue("@p5", reg.FolderPath ?? "");
                    cmd.Parameters.AddWithValue("@p6", reg.ManifestPath ?? "");

                    cmd.ExecuteNonQuery();
                }
            }
        }

        public static DataTable GetLast(int n = 50)
        {
            EnsureTables();

            using (var con = new OleDbConnection(DbSession.CurrentConnectionString))
            {
                con.Open();
                using (var cmd = con.CreateCommand())
                {
                    cmd.CommandText = "SELECT TOP " + n + " * FROM SYS_Updates ORDER BY Id DESC";

                    var dt = new DataTable();
                    using (var da = new OleDbDataAdapter(cmd))
                        da.Fill(dt);

                    return dt;
                }
            }
        }
    }
}
