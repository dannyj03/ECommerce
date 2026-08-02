using ECommerce.Data;
using Microsoft.AspNetCore.Mvc;
using ECommerce.Helpers;
using ECommerce.ViewModels;
using Microsoft.AspNetCore.Authorization;
using ECommerce.Services;

namespace ECommerce.Controllers
{
    public class CartController : Controller
    {
        private readonly PaypalClient _paypalClient;
        private readonly HshopContext db;
        private readonly IVnPayService _vnPayservice;
        private readonly INotificationService _notify;
        private readonly IGhnService _ghn;

        public CartController(HshopContext context, PaypalClient paypalClient, IVnPayService vnPayservice, INotificationService notify)
        {
            _paypalClient = paypalClient;
            db = context;
            _vnPayservice = vnPayservice;
            _notify = notify;
        }

        public List<CartItem> Cart => HttpContext.Session.Get<List<CartItem>>(MySetting.CART_KEY) ?? new List<CartItem>();

        public IActionResult Index()
        {
            return View(Cart);
        }

        public IActionResult AddToCart(int id, int quantity = 1)
        {
            var gioHang = Cart;
            var item = gioHang.SingleOrDefault(p => p.MaHh == id);
            if (item == null)
            {
                var hangHoa = db.HangHoas.SingleOrDefault(p => p.MaHh == id);
                if (hangHoa == null)
                {
                    TempData["Message"] = $"Sản phẩm với ID {id} không tồn tại.";
                    return Redirect("/404");
                }
                item = new CartItem
                {
                    MaHh = hangHoa.MaHh,
                    TenHh = hangHoa.TenHh,
                    DonGia = hangHoa.DonGia ?? 0,
                    hinh = hangHoa.Hinh ?? string.Empty,
                    SoLuong = quantity
                };
                gioHang.Add(item);
            }
            else
            {
                item.SoLuong += quantity;
            }

            HttpContext.Session.Set(MySetting.CART_KEY, gioHang);

            return RedirectToAction("Index");
        }

        public IActionResult RemoveFromCart(int id)
        {
            var gioHang = Cart;
            var item = gioHang.SingleOrDefault(p => p.MaHh == id);
            if (item != null)
            {
                gioHang.Remove(item);
                HttpContext.Session.Set(MySetting.CART_KEY, gioHang);
            }
            return RedirectToAction("Index");
        }

        [Authorize]
        [HttpGet]
        public IActionResult Checkout()
        {
            if (Cart.Count == 0)
            {
                return Redirect("/");
            }

            ViewBag.PaypalClientdId = _paypalClient.ClientId;
            return View(Cart);
        }

        [Authorize]
        [HttpPost]
        public async Task<IActionResult> Checkout(CheckoutVM model, string payment = "COD")
        {
            if (ModelState.IsValid)
            {
                if (payment == "Thanh toán VNPay")
                {

                    var vnPayModel = new VnPaymentRequestModel
                    {
                        Amount = Cart.Sum(p => p.ThanhTien),
                        CreatedDate = DateTime.Now,
                        Description = $"{model.HoTen} {model.DienThoai}",
                        FullName = model.HoTen,
                        OrderId = new Random().Next(1000, 100000)
                    };
                    return Redirect(_vnPayservice.CreatePaymentUrl(HttpContext, vnPayModel));
                }

                var customerId = HttpContext.User.Claims.SingleOrDefault(p => p.Type == MySetting.CLAIM_CUSTOMERID).Value;
                var khachHang = new KhachHang();
                if (model.GiongKhachHang)
                {
                    khachHang = db.KhachHangs.SingleOrDefault(kh => kh.MaKh == customerId);
                }

                var hoadon = new HoaDon
                {
                    MaKh = customerId,
                    HoTen = model.HoTen ?? khachHang.HoTen,
                    DiaChi = model.DiaChi ?? khachHang.DiaChi,
                    DienThoai = model.DienThoai ?? khachHang.DienThoai,
                    NgayDat = DateTime.Now,
                    CachThanhToan = "COD",
                    CachVanChuyen = "GHN",
                    PhiVanChuyen = model.PhiVanChuyen, 
                    MaTrangThai = 0,
                    GhiChu = model.GhiChu
                };

                db.Database.BeginTransaction();
                try
                {

                    db.Add(hoadon);
                    db.SaveChanges();

                    var cthds = new List<ChiTietHd>();
                    foreach (var item in Cart)
                    {
                        cthds.Add(new ChiTietHd
                        {
                            MaHd = hoadon.MaHd,
                            SoLuong = item.SoLuong,
                            DonGia = item.DonGia,
                            MaHh = item.MaHh,
                            GiamGia = 0
                        });
                    }
                    db.AddRange(cthds);
                    db.SaveChanges();
                    db.Database.CommitTransaction();
                    }
                    catch
                {
                    db.Database.RollbackTransaction();
                    return View(Cart);
                }

                try
                {
                    await _notify.ThongBaoDonHangMoiAsync(hoadon);
                }
                catch { }

                HttpContext.Session.Set<List<CartItem>>(MySetting.CART_KEY, new List<CartItem>());
            }
            return View("Success");
        }


        [Authorize]
        public IActionResult PaymentSuccess()
        {
            return View("Success");
        }

        #region Paypal payment
        [Authorize]
        [HttpPost("/Cart/create-paypal-order")]
        public async Task<IActionResult> CreatePaypalOrder(CancellationToken cancellationToken)
        {
            // Thông tin đơn hàng gửi qua Paypal
            var tongTien = Cart.Sum(p => p.ThanhTien).ToString();
            var donViTienTe = "USD";
            var maDonHangThamChieu = "DH" + DateTime.Now.Ticks.ToString();

            try
            {
                var response = await _paypalClient.CreateOrder(tongTien, donViTienTe, maDonHangThamChieu);

                return Ok(response);
            }
            catch (Exception ex)
            {
                var error = new { ex.GetBaseException().Message };
                return BadRequest(error);
            }
        }
        private async Task<HoaDon> LuuDonHang(string cachThanhToan)
        {
            var customerId = HttpContext.User.Claims.SingleOrDefault(p => p.Type == MySetting.CLAIM_CUSTOMERID)?.Value;
            var khachHang = db.KhachHangs.SingleOrDefault(kh => kh.MaKh == customerId);

            var hoadon = new HoaDon
            {
                MaKh = customerId,
                HoTen = khachHang?.HoTen,
                DiaChi = khachHang?.DiaChi,
                DienThoai = khachHang?.DienThoai,
                NgayDat = DateTime.Now,
                CachThanhToan = cachThanhToan,
                CachVanChuyen = "GRAB",
                MaTrangThai = 0
            };

            using var transaction = db.Database.BeginTransaction();
            try
            {
                db.Add(hoadon);
                db.SaveChanges();

                var cthds = Cart.Select(item => new ChiTietHd
                {
                    MaHd = hoadon.MaHd,
                    SoLuong = item.SoLuong,
                    DonGia = item.DonGia,
                    MaHh = item.MaHh,
                    GiamGia = 0
                }).ToList();

                db.AddRange(cthds);
                db.SaveChanges();
                transaction.Commit();
            }
            catch
            {
                transaction.Rollback();
                throw;
            }

            try
            {
                await _notify.ThongBaoDonHangMoiAsync(hoadon);
            }
            catch { /* log lỗi nếu cần, không throw */ }

            HttpContext.Session.Set(MySetting.CART_KEY, new List<CartItem>());
            return hoadon;
        }
        [Authorize]
        [HttpPost("/Cart/capture-paypal-order")]
        public async Task<IActionResult> CapturePaypalOrder(string orderID, CancellationToken cancellationToken)
        {
            try
            {
                var response = await _paypalClient.CaptureOrder(orderID);

                // Lưu database đơn hàng của mình
                var hoadon = await LuuDonHang("PAYPAL");


                return Ok(response);
            }
            catch (Exception ex)
            {
                var error = new { ex.GetBaseException().Message };
                return BadRequest(error);
            }
        }

        #endregion

        [Authorize]
        public IActionResult PaymentFail()
        {
            return View();
        }

        [Authorize]
        public async Task<IActionResult> PaymentCallBack()
        {
            var response = _vnPayservice.PaymentExecute(Request.Query);

            if (response == null || response.VnPayResponseCode != "00")
            {
                TempData["Message"] = $"Lỗi thanh toán VN Pay: {response.VnPayResponseCode}";
                return RedirectToAction("PaymentFail");
            }


            // Lưu đơn hàng vô database
            try
            {
                await LuuDonHang("VNPAY");
            }
            catch
            {
                TempData["Message"] = "Thanh toán thành công nhưng lưu đơn hàng thất bại, vui lòng liên hệ hỗ trợ.";
                return RedirectToAction("PaymentFail");
            }

            TempData["Message"] = $"Thanh toán VNPay thành công";
            return RedirectToAction("PaymentSuccess");
        }


        [HttpGet]
        public async Task<IActionResult> GetProvinces() => Ok(await _ghn.GetProvincesAsync());

        [HttpGet]
        public async Task<IActionResult> GetDistricts(int provinceId) => Ok(await _ghn.GetDistrictsAsync(provinceId));

        [HttpGet]
        public async Task<IActionResult> GetWards(int districtId) => Ok(await _ghn.GetWardsAsync(districtId));

        [HttpGet]
        public async Task<IActionResult> TinhPhiShip(int toDistrictId, string toWardCode)
        {
            try
            {
                var weight = Cart.Sum(p => p.SoLuong) * 300; // ước lượng 300g/sản phẩm, chỉnh theo thực tế
                var fee = await _ghn.CalculateFeeAsync(toDistrictId, toWardCode, weight);
                return Ok(new { fee });
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }
    }
}