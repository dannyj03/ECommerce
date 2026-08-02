using ECommerce.Data;
using ECommerce.Helpers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.Controllers
{
    [Authorize(AuthenticationSchemes = MySetting.ADMIN_SCHEME)]
    [PhanQuyen(2, "Xem")]
    public class HoaDonAdminController : Controller
    {
        private readonly HshopContext _db;
        private readonly INotificationService _notify;

        public HoaDonAdminController(HshopContext db, INotificationService notify)
        {
            _db = db;
            _notify = notify;
        }

        public async Task<IActionResult> Index()
        {
            var list = await _db.HoaDons
                .Include(h => h.MaTrangThaiNavigation)
                .Include(h => h.MaKhNavigation)
                .OrderByDescending(h => h.NgayDat)
                .ToListAsync();

            return View(list);
        }

        public async Task<IActionResult> Detail(int id)
        {
            var hoaDon = await _db.HoaDons
                .Include(h => h.MaTrangThaiNavigation)
                .Include(h => h.MaKhNavigation)
                .Include(h => h.ChiTietHds).ThenInclude(ct => ct.MaHhNavigation)
                .FirstOrDefaultAsync(h => h.MaHd == id);

            if (hoaDon == null) return NotFound();

            ViewBag.DanhSachTrangThai = await _db.TrangThais.ToListAsync();
            return View(hoaDon);
        }

        [HttpPost]
        [PhanQuyen(2, "Sua")]
        public async Task<IActionResult> CapNhatTrangThai(int maHd, int trangThaiMoi)
        {
            var hoaDon = await _db.HoaDons.FirstOrDefaultAsync(h => h.MaHd == maHd);
            if (hoaDon == null) return NotFound();

            hoaDon.MaTrangThai = trangThaiMoi;
            await _db.SaveChangesAsync();

            try
            {
                await _notify.ThongBaoDoiTrangThaiAsync(hoaDon);
            }
            catch { /* không để lỗi thông báo ảnh hưởng cập nhật DB */ }

            return RedirectToAction("Detail", new { id = maHd });
        }
    }
}