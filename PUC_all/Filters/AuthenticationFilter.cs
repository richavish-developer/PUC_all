using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using PUC_all.Helper;
using PUC_all.Models;

namespace PUC.Filters
{
    public class AuthenticationFilter : IAsyncActionFilter
    {
        private readonly ApplicationDbContext _context;

        public AuthenticationFilter(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            var userData = UserCookieHelper.GetUserDataFromCookie(context.HttpContext.Request);

            if (userData == null || userData.UserId == 0)
            {
                context.Result = new RedirectToActionResult("Login", "Home", null);
                return;
            }

            var user = _context.Login.FirstOrDefault(u => u.Id == userData.UserId);

            if (user == null)
            {
                context.HttpContext.Response.Cookies.Delete("PUC_UserData");
                context.Result = new RedirectToActionResult("Login", "Home", null);
                return;
            }

            await next();
        }
    }
}
