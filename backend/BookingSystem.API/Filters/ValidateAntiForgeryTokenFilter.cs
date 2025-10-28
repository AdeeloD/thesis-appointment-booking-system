using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace BookingSystem.API.Filters
{
 
    public class ValidateAntiForgeryTokenFilter : IAsyncActionFilter
    {
        private readonly IAntiforgery _antiforgery;

        public ValidateAntiForgeryTokenFilter(IAntiforgery antiforgery)
        {
            _antiforgery = antiforgery;
        }

        public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            
            if (context.HttpContext.Request.Method != "GET")
            {
                try
                {
                    await _antiforgery.ValidateRequestAsync(context.HttpContext);
                }
                catch (AntiforgeryValidationException)
                {
                    context.Result = new BadRequestObjectResult(new
                    {
                        success = false,
                        message = "Invalid or missing CSRF token"
                    });
                    return;
                }
            }

            await next();
        }
    }

    
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
    public class ValidateApiAntiForgeryTokenAttribute : ServiceFilterAttribute
    {
        public ValidateApiAntiForgeryTokenAttribute() : base(typeof(ValidateAntiForgeryTokenFilter))
        {
        }
    }
}
