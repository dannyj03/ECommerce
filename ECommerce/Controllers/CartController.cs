using ECommerce.Data;
using Microsoft.AspNetCore.Mvc;
using ECommerce.Helpers;
using ECommerce.ViewModels;
using Microsoft.AspNetCore.Authorization;
using ECommerce.Services;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.Controllers
{
    public class CartController : Controller
    {
        private const string PendingCheckoutKey = "PENDING_CHECKOUT";

        private readonly PaypalClient _paypalClient;
        private readonly HshopContext db;
        private readonly IVnPayService _vnPayservice;
        private readonly INotificationService _notify;
        private readonly IGhnService _ghn;

        public CartController(HshopContext context, PaypalClient paypalClient, IVnPayService vnPayservice, INotificationService notify, IGhnService ghn)
        {
            _paypalClient = paypalClient;
            db = context;
            _vnPayservice = vnPayservice;
            _notify = notify;
            _ghn = ghn;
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

        private async Task<int> TinhLaiPhiVanChuyen(CheckoutVM model)
        {
            if (model.DistrictId <= 0 ||
                string.IsNullOrWhiteSpace(model.WardCode))
            {
                throw new Exception(
                    "Địa chỉ GHN không hợp lệ.");
            }

            const int weightPerProduct = 300;

            var weight = Cart.Sum(
                item => item.SoLuong * weightPerProduct);

            weight = Math.Max(weight, 200);

            return await _ghn.CalculateFeeAsync(
                model.DistrictId,
                model.WardCode,
                weight);
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Checkout(CheckoutVM model, string payment = "COD")
        {
            // 1. Kiểm tra giỏ hàng
            if (Cart == null || Cart.Count == 0)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Giỏ hàng đang trống.");
            }

            // 2. Lấy mã khách hàng đăng nhập
            var customerId = HttpContext.User.Claims
                .SingleOrDefault(
                    p => p.Type == MySetting.CLAIM_CUSTOMERID)
                ?.Value;

            if (string.IsNullOrWhiteSpace(customerId))
            {
                return RedirectToAction(
                    "DangNhap",
                    "KhachHang");
            }

            // 3. Lấy thông tin khách hàng từ database
            var khachHang = db.KhachHangs
                .SingleOrDefault(
                    kh => kh.MaKh == customerId);

            if (khachHang == null)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Không tìm thấy thông tin khách hàng.");
            }

            // 4. Nếu chọn giống thông tin tài khoản
            if (model.GiongKhachHang && khachHang != null)
            {
                model.HoTen = khachHang.HoTen;
                model.DiaChi = khachHang.DiaChi;
                model.DienThoai = khachHang.DienThoai;
            }

            // 5. Kiểm tra thông tin người nhận
            if (string.IsNullOrWhiteSpace(model.HoTen))
            {
                ModelState.AddModelError(
                    nameof(model.HoTen),
                    "Vui lòng nhập tên người nhận.");
            }

            if (string.IsNullOrWhiteSpace(model.DiaChi))
            {
                ModelState.AddModelError(
                    nameof(model.DiaChi),
                    "Vui lòng nhập địa chỉ nhận hàng.");
            }

            if (string.IsNullOrWhiteSpace(model.DienThoai))
            {
                ModelState.AddModelError(
                    nameof(model.DienThoai),
                    "Vui lòng nhập số điện thoại.");
            }

            if (model.DistrictId <= 0)
            {
                ModelState.AddModelError(
                    nameof(model.DistrictId),
                    "Vui lòng chọn quận/huyện.");
            }

            if (string.IsNullOrWhiteSpace(model.WardCode))
            {
                ModelState.AddModelError(
                    nameof(model.WardCode),
                    "Vui lòng chọn phường/xã.");
            }

            // Nếu dữ liệu không hợp lệ thì quay lại Checkout
            if (!ModelState.IsValid)
            {
                ViewBag.PaypalClientdId =
                    _paypalClient.ClientId;

                return View(Cart);
            }

            // 6. Server gọi GHN tính lại phí ship
            int shippingFee;

            try
            {
                shippingFee =
                    await TinhLaiPhiVanChuyen(model);
            }
            catch (Exception ex)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Không tính được phí vận chuyển: "
                    + ex.Message);

                ViewBag.PaypalClientdId =
                    _paypalClient.ClientId;

                return View(Cart);
            }

            // 7. Xử lý thanh toán VNPay
            if (payment == "Thanh toán VNPay")
            {
                var tongTienHang =
                    Cart.Sum(p => p.ThanhTien);

                var tongThanhToan =
                    tongTienHang + shippingFee;

                var vnPayModel =
                    new VnPaymentRequestModel
                    {
                        // Phải cộng phí ship
                        Amount = tongThanhToan,

                        CreatedDate = DateTime.Now,

                        Description =
                            $"{model.HoTen} {model.DienThoai}",

                        FullName =
                            model.HoTen ?? string.Empty,

                        OrderId =
                            Random.Shared.Next(
                                1000,
                                100000)
                    };

                /*
                 * Tạm thời lưu thông tin Checkout vào Session
                 * để callback VNPay lấy lại được địa chỉ và phí ship.
                 */
                var pendingCheckout =
                    new PendingCheckoutVM
                    {
                        HoTen =
                            model.HoTen ?? string.Empty,

                        DiaChi =
                            model.DiaChi ?? string.Empty,

                        DienThoai =
                            model.DienThoai ?? string.Empty,

                        GhiChu =
                            model.GhiChu,

                        ProvinceId =
                            model.ProvinceId,

                        ProvinceName =
                            model.ProvinceName
                            ?? string.Empty,

                        DistrictId =
                            model.DistrictId,

                        DistrictName =
                            model.DistrictName
                            ?? string.Empty,

                        WardCode =
                            model.WardCode,

                        WardName =
                            model.WardName
                            ?? string.Empty,

                        PhiVanChuyen =
                            shippingFee,

                        TongTienHang = 
                            Convert.ToDecimal(tongTienHang),

                        TongThanhToan = 
                            Convert.ToDecimal(tongThanhToan)
                    };

                HttpContext.Session.Set(
                    "PENDING_CHECKOUT",
                    pendingCheckout);

                return Redirect(
                    _vnPayservice.CreatePaymentUrl(
                        HttpContext,
                        vnPayModel));
            }

            // 8. Chỉ cho phép COD nếu không phải VNPay
            if (payment != "Đặt hàng (COD)" &&
                payment != "COD")
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Phương thức thanh toán không hợp lệ.");

                ViewBag.PaypalClientdId =
                    _paypalClient.ClientId;

                return View(Cart);
            }

            // 9. Ghép địa chỉ đầy đủ
            var fullAddress = string.Join(
                ", ",
                new[]
                {
            model.DiaChi,
            model.WardName,
            model.DistrictName,
            model.ProvinceName
                }
                .Where(
                    value =>
                        !string.IsNullOrWhiteSpace(value)));

            // 10. Tạo hóa đơn COD
            var hoadon = new HoaDon
            {
                MaKh = customerId,

                HoTen =
                    model.HoTen,

                DiaChi =
                    fullAddress,

                DienThoai =
                    model.DienThoai,

                NgayDat =
                    DateTime.Now,

                CachThanhToan =
                    "COD",

                CachVanChuyen =
                    "GHN",

                // Dùng phí server tính lại
                PhiVanChuyen =
                    shippingFee,

                MaTrangThai =
                    0,

                GhiChu =
                    model.GhiChu
            };

            // 11. Lưu hóa đơn và chi tiết hóa đơn
            await using var transaction =
                await db.Database.BeginTransactionAsync();

            try
            {
                db.Add(hoadon);

                await db.SaveChangesAsync();

                var cthds = new List<ChiTietHd>();

                foreach (var item in Cart)
                {
                    cthds.Add(
                        new ChiTietHd
                        {
                            MaHd =
                                hoadon.MaHd,

                            SoLuong =
                                item.SoLuong,

                            DonGia =
                                item.DonGia,

                            MaHh =
                                item.MaHh,

                            GiamGia =
                                0
                        });
                }

                db.AddRange(cthds);

                await db.SaveChangesAsync();

                await transaction.CommitAsync();
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();

                ModelState.AddModelError(
                    string.Empty,
                    "Không thể lưu đơn hàng: "
                    + ex.Message);

                ViewBag.PaypalClientdId =
                    _paypalClient.ClientId;

                return View(Cart);
            }

            // 12. Gửi thông báo đơn hàng mới
            try
            {
                await _notify
                    .ThongBaoDonHangMoiAsync(hoadon);
            }
            catch
            {
                // Thông báo lỗi không làm hủy đơn hàng
            }

            // 13. Xóa giỏ hàng sau khi lưu thành công
            HttpContext.Session.Set(
                MySetting.CART_KEY,
                new List<CartItem>());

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
        private async Task<HoaDon> LuuDonHang(CheckoutVM model, string cachThanhToan, int shippingFee)
        {
            // Lấy mã khách hàng đang đăng nhập
            var customerId = HttpContext.User.Claims
                .SingleOrDefault(
                    p => p.Type == MySetting.CLAIM_CUSTOMERID)
                ?.Value;

            if (string.IsNullOrWhiteSpace(customerId))
            {
                throw new Exception(
                    "Không xác định được khách hàng đăng nhập.");
            }

            if (Cart.Count == 0)
            {
                throw new Exception(
                    "Giỏ hàng đang trống.");
            }

            // Ghép địa chỉ nhà + phường + quận + tỉnh
            var fullAddress = string.Join(
                ", ",
                new[]
                {
            model.DiaChi,
            model.WardName,
            model.DistrictName,
            model.ProvinceName
                }
                .Where(
                    value => !string.IsNullOrWhiteSpace(value)));

            // Tạo hóa đơn
            var hoadon = new HoaDon
            {
                MaKh = customerId,

                HoTen = model.HoTen,

                DiaChi = fullAddress,

                DienThoai = model.DienThoai,

                NgayDat = DateTime.Now,

                CachThanhToan = cachThanhToan,

                CachVanChuyen = "GHN",

                // Phí được server tính từ GHN
                PhiVanChuyen = shippingFee,

                ProvinceId = model.ProvinceId,
                ProvinceName = model.ProvinceName,

                DistrictId = model.DistrictId,
                DistrictName = model.DistrictName,

                WardCode = model.WardCode,
                WardName = model.WardName,

                // Các trường này để sau này lưu mã vận đơn thật từ GHN
                GhnOrderCode = null,
                GhnStatus = null,
                GhnError = null,

                MaTrangThai = 0,

                GhiChu = model.GhiChu
            };

            // Mở transaction
            await using var transaction =
                await db.Database.BeginTransactionAsync();

            try
            {
                // Lưu hóa đơn trước để lấy MaHd
                db.Add(hoadon);

                await db.SaveChangesAsync();

                // Tạo danh sách chi tiết hóa đơn
                var cthds = new List<ChiTietHd>();

                foreach (var item in Cart)
                {
                    cthds.Add(new ChiTietHd
                    {
                        MaHd = hoadon.MaHd,

                        MaHh = item.MaHh,

                        SoLuong = item.SoLuong,

                        DonGia = item.DonGia,

                        GiamGia = 0
                    });
                }

                // Lưu chi tiết hóa đơn
                db.AddRange(cthds);

                await db.SaveChangesAsync();

                // Xác nhận transaction
                await transaction.CommitAsync();
            }
            catch
            {
                await transaction.RollbackAsync();

                throw;
            }

            // Gửi thông báo cho admin
            try
            {
                await _notify.ThongBaoDonHangMoiAsync(
                    hoadon);
            }
            catch
            {
                // Thông báo lỗi không làm hủy đơn
            }

            // Chỉ xóa giỏ hàng khi lưu đơn thành công
            HttpContext.Session.Set(
                MySetting.CART_KEY,
                new List<CartItem>());

            // Xóa dữ liệu Checkout đang chờ
            HttpContext.Session.Remove(
                "PENDING_CHECKOUT");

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
                //var hoadon = await LuuDonHang("PAYPAL");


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
            var response =
                _vnPayservice.PaymentExecute(
                    Request.Query);

            if (response == null ||
                response.VnPayResponseCode != "00")
            {
                TempData["Message"] =
                    "Thanh toán VNPay không thành công.";

                return RedirectToAction(
                    nameof(PaymentFail));
            }

            var pendingCheckout =
                HttpContext.Session.Get<PendingCheckoutVM>(
                    PendingCheckoutKey);

            if (pendingCheckout == null)
            {
                TempData["Message"] =
                    "Thanh toán thành công nhưng không tìm thấy thông tin giao hàng.";

                return RedirectToAction(
                    nameof(PaymentFail));
            }

            if (Cart.Count == 0)
            {
                TempData["Message"] =
                    "Thanh toán thành công nhưng giỏ hàng không còn dữ liệu.";

                return RedirectToAction(
                    nameof(PaymentFail));
            }

            // Tính lại phí lần cuối tại server.
            int verifiedShippingFee;

            try
            {
                const int weightPerProduct = 300;

                var weight = Cart.Sum(
                    item => item.SoLuong *
                            weightPerProduct);

                weight = Math.Max(weight, 200);

                verifiedShippingFee =
                    await _ghn.CalculateFeeAsync(
                        pendingCheckout.DistrictId,
                        pendingCheckout.WardCode,
                        weight);
            }
            catch
            {
                // Có thể dùng phí đã xác nhận trước lúc chuyển VNPay.
                verifiedShippingFee =
                    pendingCheckout.PhiVanChuyen;
            }

            var checkoutModel =
                new CheckoutVM
                {
                    HoTen = pendingCheckout.HoTen,
                    DiaChi = pendingCheckout.DiaChi,
                    DienThoai = pendingCheckout.DienThoai,
                    GhiChu = pendingCheckout.GhiChu,

                    ProvinceId =
                        pendingCheckout.ProvinceId,

                    ProvinceName =
                        pendingCheckout.ProvinceName,

                    DistrictId =
                        pendingCheckout.DistrictId,

                    DistrictName =
                        pendingCheckout.DistrictName,

                    WardCode =
                        pendingCheckout.WardCode,

                    WardName =
                        pendingCheckout.WardName
                };

            try
            {
                await LuuDonHang(
                    checkoutModel,
                    "VNPAY",
                    verifiedShippingFee);
            }
            catch
            {
                TempData["Message"] =
                    "Thanh toán thành công nhưng lưu đơn hàng thất bại. Vui lòng liên hệ hỗ trợ.";

                return RedirectToAction(
                    nameof(PaymentFail));
            }

            TempData["Message"] =
                "Thanh toán VNPay thành công.";

            return RedirectToAction(
                nameof(PaymentSuccess));
        }


        [HttpGet]
        public async Task<IActionResult> GetProvinces()
        {
            try
            {
                var provinces =
                    await _ghn.GetProvincesAsync();

                return Ok(provinces);
            }
            catch (Exception ex)
            {
                return BadRequest(new
                {
                    message = ex.Message
                });
            }
        }

        [HttpGet]
        public async Task<IActionResult> GetDistricts(
            int provinceId)
        {
            try
            {
                if (provinceId <= 0)
                {
                    return BadRequest(new
                    {
                        message = "Mã tỉnh/thành không hợp lệ."
                    });
                }

                var districts =
                    await _ghn.GetDistrictsAsync(
                        provinceId);

                return Ok(districts);
            }
            catch (Exception ex)
            {
                return BadRequest(new
                {
                    message = ex.Message
                });
            }
        }

        [HttpGet]
        public async Task<IActionResult> GetWards(
            int districtId)
        {
            try
            {
                if (districtId <= 0)
                {
                    return BadRequest(new
                    {
                        message = "Mã quận/huyện không hợp lệ."
                    });
                }

                var wards =
                    await _ghn.GetWardsAsync(
                        districtId);

                return Ok(wards);
            }
            catch (Exception ex)
            {
                return BadRequest(new
                {
                    message = ex.Message
                });
            }
        }

        [Authorize]
        [HttpGet]
        public async Task<IActionResult> TinhPhiShip(
            int toDistrictId,
            string toWardCode)
        {
            try
            {
                if (Cart.Count == 0)
                {
                    return BadRequest(new
                    {
                        message = "Giỏ hàng đang trống."
                    });
                }

                if (toDistrictId <= 0)
                {
                    return BadRequest(new
                    {
                        message = "Quận/huyện không hợp lệ."
                    });
                }

                if (string.IsNullOrWhiteSpace(toWardCode))
                {
                    return BadRequest(new
                    {
                        message = "Phường/xã không hợp lệ."
                    });
                }

                const int weightPerProduct = 300;

                var weight = Cart.Sum(
                    item => item.SoLuong * weightPerProduct);

                weight = Math.Max(weight, 200);

                var fee = await _ghn.CalculateFeeAsync(
                    toDistrictId,
                    toWardCode,
                    weight);

                return Ok(new
                {
                    fee,
                    weight
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new
                {
                    message = ex.Message
                });
            }
        }
    }
}