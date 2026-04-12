using BlazorPracticeApp.Api.ContextDatabase;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;

namespace BlazorPracticeApp.Api.JWT
{
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
    public class SessionAuthorizeAttribute : Attribute, IAsyncActionFilter
    {
        public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            var db = context.HttpContext.RequestServices.GetRequiredService<ContextDb>();
            var token = context.HttpContext.Request.Headers["Authorization"].FirstOrDefault();

            if (string.IsNullOrEmpty(token))
            {
                context.Result = new JsonResult(new { error = "Сессия не передана" }) { StatusCode = 401 };
                return;
            }

            var session = await db.Sessions.Include(p => p.Users).FirstOrDefaultAsync(p => p.Token == token);
            if (session == null)
            {
                context.Result = new JsonResult(new { error = "Сессия недействительна" }) { StatusCode = 401 };
                return;
            }

            context.HttpContext.Items["CurrentUserId"] = session.UserId;
            await next();
        }
    }
}
