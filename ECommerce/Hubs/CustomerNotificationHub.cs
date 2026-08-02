using ECommerce.Helpers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.SignalR;

namespace ECommerce.Hubs
{
    [Authorize] // scheme mặc định = khách hàng
    public class CustomerNotificationHub : Hub
    {
        public static string GroupName(string maKh) => $"customer-{maKh}";

        public override async Task OnConnectedAsync()
        {
            var maKh = Context.User?.FindFirst(MySetting.CLAIM_CUSTOMERID)?.Value;
            if (!string.IsNullOrEmpty(maKh))
            {
                await Groups.AddToGroupAsync(Context.ConnectionId, GroupName(maKh));
            }
            await base.OnConnectedAsync();
        }
    }
}
