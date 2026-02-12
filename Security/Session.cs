using System;

namespace LEGYAS.Security
{
    /// <summary>
    /// Estado de sesión global (usuario activo).
    /// Compatible con .NET Framework 4.8 / C# 7.3.
    /// </summary>
    public static class Session
    {
        public static int UserId { get; private set; }
        public static string UserLogin { get; private set; } = "";
        public static string UserName { get; private set; } = "";
        public static string Role { get; private set; } = "USER";
        public static DateTime LoginTime { get; private set; } = DateTime.MinValue;

        public static bool IsLoggedIn
        {
            get { return UserId > 0 && !string.IsNullOrWhiteSpace(UserLogin); }
        }

        public static bool IsAdmin
        {
            get { return string.Equals(Role, "ADMIN", StringComparison.OrdinalIgnoreCase); }
        }

        /// <summary>
        /// Establece el usuario activo en la sesión.
        /// </summary>
        public static void Login(int userId, string userLogin, string userName, string role)
        {
            UserId = userId;
            UserLogin = (userLogin ?? "").Trim();
            UserName = (userName ?? "").Trim();

            if (string.IsNullOrWhiteSpace(UserName))
                UserName = UserLogin;

            Role = (role ?? "USER").Trim().ToUpperInvariant();
            if (Role != "ADMIN" && Role != "USER")
                Role = "USER";

            LoginTime = DateTime.Now;
        }

        /// <summary>
        /// Limpia la sesión.
        /// </summary>
        public static void Logout()
        {
            UserId = 0;
            UserLogin = "";
            UserName = "";
            Role = "USER";
            LoginTime = DateTime.MinValue;
        }
    }
}
