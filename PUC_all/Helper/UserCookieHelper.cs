using System.Text.Json;
using Microsoft.AspNetCore.Http;

namespace PUC_all.Helper
{
    public class UserCookieData
    {
        public int UserId { get; set; }
        public string UserName { get; set; }
        public string Name { get; set; }
        public string Branch { get; set; }
        public string VehicleTable { get; set; }
        public string InsuranceTable { get; set; }
    }

    public static class UserCookieHelper
    {
        private const string COOKIE_NAME = "PUC_UserData";
        private const int COOKIE_EXPIRATION_HOURS = 9;

        /// <summary>
        /// Get user data from cookie
        /// </summary>
        public static UserCookieData GetUserDataFromCookie(HttpRequest request)
        {
            try
            {
                if (request == null)
                    return null;

                var userDataCookie = request.Cookies[COOKIE_NAME];

                if (string.IsNullOrEmpty(userDataCookie))
                {
                    return null;
                }

                var userData = JsonSerializer.Deserialize<UserCookieData>(userDataCookie);
                return userData;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error reading cookie: {ex.Message}");
                return null;
            }
        }

        /// <summary>
        /// Set user data in cookie with extended lifetime
        /// </summary>
        public static void SetUserDataCookie(HttpResponse response, UserCookieData userData)
        {
            try
            {
                if (response == null || userData == null)
                    return;

                var json = System.Text.Json.JsonSerializer.Serialize(userData);

                var cookieOptions = new CookieOptions
                {
                    HttpOnly = true,
                    Secure = false, // Set to true on production HTTPS
                    SameSite = SameSiteMode.Lax, // Use Lax for local testing
                    Expires = DateTimeOffset.UtcNow.AddHours(9),
                    IsEssential = true,
                    Path = "/"
                };

                response.Cookies.Append("PUC_UserData", json, cookieOptions);

                System.Diagnostics.Debug.WriteLine($"🍪 Cookie appended: PUC_UserData");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"❌ Error setting cookie: {ex.Message}");
            }
        }

        /// <summary>
        /// Remove user data from cookie (logout)
        /// </summary>
        public static void RemoveUserDataCookie(HttpResponse response)
        {
            try
            {
                if (response == null)
                    return;

                response.Cookies.Delete(COOKIE_NAME);
                System.Diagnostics.Debug.WriteLine("User cookie deleted");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error deleting cookie: {ex.Message}");
            }
        }

        /// <summary>
        /// Check if user is authenticated
        /// </summary>
        public static bool IsUserAuthenticated(HttpRequest request)
        {
            var userData = GetUserDataFromCookie(request);
            return userData != null && !string.IsNullOrEmpty(userData.UserName);
        }
    }
}
