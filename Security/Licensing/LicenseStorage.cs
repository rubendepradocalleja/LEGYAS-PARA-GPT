using System;
using System.IO;
using System.Text;

namespace LEGYAS.Security.Licensing
{
    public static class LicenseStorage
    {
        public static string RootDir
        {
            get
            {
                var dir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
                    "LEGYAS",
                    "Licensing");
                return dir;
            }
        }

        public static string LicensePath => Path.Combine(RootDir, "license.legyas");
        public static string ClockPath => Path.Combine(RootDir, "lastSeenUtc.dat");

        public static void EnsureDir()
        {
            try { Directory.CreateDirectory(RootDir); } catch { }
        }

        public static string LoadRaw()
        {
            try
            {
                if (!File.Exists(LicensePath)) return null;
                return File.ReadAllText(LicensePath, Encoding.UTF8);
            }
            catch { return null; }
        }

        public static bool SaveRaw(string raw)
        {
            try
            {
                EnsureDir();
                File.WriteAllText(LicensePath, raw ?? "", Encoding.UTF8);
                return true;
            }
            catch { return false; }
        }

        public static bool Remove()
        {
            try
            {
                if (File.Exists(LicensePath)) File.Delete(LicensePath);
                return true;
            }
            catch { return false; }
        }
    }
}
