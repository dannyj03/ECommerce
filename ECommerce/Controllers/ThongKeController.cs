using ECommerce.Data;
using ECommerce.Helpers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ECommerce.ViewModels;
using Microsoft.EntityFrameworkCore;

[Authorize(AuthenticationSchemes = MySetting.ADMIN_SCHEME)]
[PhanQuyen(4, "Xem")] // 4 = MaTrang của trang Thống kê
public class ThongKeController : Controller
{
    private readonly HshopContext _db;
    public ThongKeController(HshopContext db) => _db = db;

    public async Task<IActionResult> Index()
    {
        var vm = new ThongKeVM
        {
            DoanhThuTheoThang = await _db.ChiTietHds
    .Where(ct => ct.MaHdNavigation.MaTrangThai >= 1)
    .GroupBy(ct => new { ct.MaHdNavigation.NgayDat.Year, ct.MaHdNavigation.NgayDat.Month })
    .Select(g => new DoanhThuThang
    {
        Nam = g.Key.Year,
        Thang = g.Key.Month,
        DoanhThu = g.Sum(ct => ct.DonGia * ct.SoLuong * (1 - ct.GiamGia))
    })
    .OrderBy(x => x.Nam).ThenBy(x => x.Thang)
    .ToListAsync(),

            TopSanPham = await _db.ChiTietHds
                    .GroupBy(ct => ct.MaHh)
                    .Select(g => new TopSanPham
                    {
                        TenHH = g.First().MaHhNavigation.TenHh,
                        SoLuongBan = g.Sum(x => x.SoLuong)
                    })
                    .OrderByDescending(x => x.SoLuongBan)
                    .Take(10)
                    .ToListAsync(),

            DonHangTheoTrangThai = await _db.HoaDons
                    .GroupBy(h => h.MaTrangThai)
                    .Select(g => new DonTheoTrangThai
                    {
                        TrangThai = g.Key,
                        SoLuong = g.Count()
                    })
                    .ToListAsync()
        };
        return View(vm);
    }
}