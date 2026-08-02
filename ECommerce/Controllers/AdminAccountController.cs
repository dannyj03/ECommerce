using ECommerce.Data;
using ECommerce.Helpers;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.Controllers
{
    public class AdminAccountController : Controller
    {
        private readonly HshopContext _db;
        public AdminAccountController(HshopContext db) => _db = db;

        [HttpGet]
        public IActionResult DangNhap() => View();

        [HttpPost]
        public async Task<IActionResult> DangNhap(string maNV, string matKhau)
        {
            var nv = await _db.NhanViens.FirstOrDefaultAsync(x => x.MaNv == maNV && x.MatKhau == matKhau);
            if (nv == null)
            {
                ModelState.AddModelError("", "Sai tài khoản hoặc mật khẩu");
                return View();
            }

            var phanCong = await _db.PhanCongs
                .FirstOrDefaultAsync(x => x.MaNv == maNV && x.HieuLuc == true);

            var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, nv.MaNv),
            new Claim(ClaimTypes.Name, nv.HoTen),
            new Claim("MaPb", phanCong?.MaPb ?? "")
        };

            var identity = new ClaimsIdentity(claims, MySetting.ADMIN_SCHEME);
            await HttpContext.SignInAsync(MySetting.ADMIN_SCHEME, new ClaimsPrincipal(identity));

            return RedirectToAction("Index", "ThongKe");
        }

        public async Task<IActionResult> DangXuat()
        {
            await HttpContext.SignOutAsync(MySetting.ADMIN_SCHEME);
            return RedirectToAction("DangNhap");
        }

        public IActionResult AccessDenied() => View();
    }
}
