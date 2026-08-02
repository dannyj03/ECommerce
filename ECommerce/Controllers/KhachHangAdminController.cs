using ECommerce.Data;
using ECommerce.Helpers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.Controllers
{
    [Authorize(AuthenticationSchemes = MySetting.ADMIN_SCHEME)]
    [PhanQuyen(5, "Xem")]
    public class KhachHangAdminController : Controller
    {
        private readonly HshopContext _db;
        public KhachHangAdminController(HshopContext db) => _db = db;

        public async Task<IActionResult> Index()
        {
            var list = await _db.KhachHangs
                .OrderBy(kh => kh.VaiTro)
                .ThenBy(kh => kh.HoTen)
                .ToListAsync();

            return View(list);
        }

        [HttpPost]
        [PhanQuyen(5, "Sua")] // riêng action khóa cần quyền Sửa
        public async Task<IActionResult> ToggleKhoa(string maKh)
        {
            var kh = await _db.KhachHangs.FirstOrDefaultAsync(x => x.MaKh == maKh);
            if (kh == null) return NotFound();

            kh.HieuLuc = !kh.HieuLuc;
            await _db.SaveChangesAsync();

            return RedirectToAction("Index");
        }
    }
}