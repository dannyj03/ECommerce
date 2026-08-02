using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace ECommerce.Helpers
{
    // Helpers/PhanQuyenAttribute.cs
    public class PhanQuyenAttribute : Attribute, IAsyncAuthorizationFilter
    {
        private readonly int _maTrang;
        private readonly string _quyen;

        public PhanQuyenAttribute(int maTrang, string quyen = "Xem")
        {
            _maTrang = maTrang;
            _quyen = quyen;
        }

        public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
        {
            var user = context.HttpContext.User;
            if (!user.Identity?.IsAuthenticated ?? true)
            {
                context.Result = new RedirectToActionResult("DangNhap", "AdminAccount", null);
                return;
            }

            var maPB = user.FindFirst("MaPB")?.Value;
            var service = context.HttpContext.RequestServices.GetRequiredService<IPhanQuyenService>();

            if (maPB == null || !await service.CoQuyenAsync(maPB, _maTrang, _quyen))
            {
                context.Result = new RedirectToActionResult("AccessDenied", "AdminAccount", null);
            }
        }
    }
}
