using Microsoft.EntityFrameworkCore;
using ECommerce.Data;

namespace ECommerce.Helpers
{
    public interface IPhanQuyenService
    {
        Task<bool> CoQuyenAsync(string maPB, int maTrang, string quyen); // quyen: "Xem","Them","Sua","Xoa"
    }
    public class PhanQuyenService : IPhanQuyenService
    {
        private readonly HshopContext _db;
        public PhanQuyenService(HshopContext db) => _db = db;

        public async Task<bool> CoQuyenAsync(string maPB, int maTrang, string quyen)
        {
            var pq = await _db.PhanQuyens
                .FirstOrDefaultAsync(x => x.MaPb == maPB && x.MaTrang == maTrang);
            if (pq == null) return false;

            return quyen switch
            {
                "Them" => pq.Them,
                "Sua" => pq.Sua,
                "Xoa" => pq.Xoa,
                _ => pq.Xem
            };
        }
    }
}
