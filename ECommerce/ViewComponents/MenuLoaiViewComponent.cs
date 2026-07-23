using ECommerce.Data;
using ECommerce.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace ECommerce.ViewComponents
{
    public class MenuLoaiViewComponent : ViewComponent
    {
        private readonly HshopContext db;
        public MenuLoaiViewComponent(HshopContext context) => db = context;

        public IViewComponentResult Invoke()
        {
            var data = db.Loais.Select(lo => new MenuLoaiViewModel{
                MaLoai = lo.MaLoai, 
                TenLoai =lo.TenLoai, 
                SoLuong = lo.HangHoas.Count()
            }).OrderBy(p => p.TenLoai);
            return View(data);  //Default.html
        }
    }
}
