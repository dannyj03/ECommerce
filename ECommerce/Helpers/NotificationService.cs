using ECommerce.Data;
using ECommerce.Hubs;
using Microsoft.AspNetCore.SignalR;

namespace ECommerce.Helpers
{
    public interface INotificationService
    {
        Task ThongBaoDonHangMoiAsync(HoaDon hoaDon);
        Task ThongBaoDoiTrangThaiAsync(HoaDon hoaDon);
    }

    public class NotificationService : INotificationService
    {
        private readonly IHubContext<AdminNotificationHub> _adminHub;
        private readonly IHubContext<CustomerNotificationHub> _customerHub;

        public NotificationService(IHubContext<AdminNotificationHub> adminHub, IHubContext<CustomerNotificationHub> customerHub)
        {
            _adminHub = adminHub;
            _customerHub = customerHub;
        }

        public Task ThongBaoDonHangMoiAsync(HoaDon hoaDon)
        {
            return _adminHub.Clients.Group(AdminNotificationHub.AdminGroup)
                .SendAsync("NewOrder", new
                {
                    maHd = hoaDon.MaHd,
                    hoTen = hoaDon.HoTen,
                    ngayDat = hoaDon.NgayDat.ToString("HH:mm dd/MM/yyyy")
                });
        }

        public Task ThongBaoDoiTrangThaiAsync(HoaDon hoaDon)
        {
            return _customerHub.Clients.Group(CustomerNotificationHub.GroupName(hoaDon.MaKh))
                .SendAsync("OrderStatusChanged", new
                {
                    maHd = hoaDon.MaHd,
                    trangThai = hoaDon.MaTrangThai
                });
        }
    }
}
