using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;

namespace WebsiteBanHang.Controllers
{
    public class OrderController : Controller
    {
        // GET: /Order/Checkout
        public IActionResult Checkout()
        {
            // Kiểm tra xem người dùng đã đăng nhập chưa, nếu chưa bắt đăng nhập
            if (string.IsNullOrEmpty(HttpContext.Session.GetString("UserEmail")))
            {
                return RedirectToAction("Login", "Account");
            }

            // Giả lập lấy tổng tiền từ ViewBag hoặc Session của giỏ hàng qua
            // Trong thực tế, bạn sẽ tính tổng tiền từ Database hoặc Session Cart giống bên trang Giỏ hàng
            ViewBag.TotalAmount = HttpContext.Session.GetString("TotalAmount") ?? "0";

            return View();
        }

        // POST: /Order/ProcessCheckout
        [HttpPost]
        public IActionResult ProcessCheckout(string fullName, string phoneNumber, string address, string paymentMethod, string note)
        {
            // 1. Tại đây bạn viết logic lưu thông tin đơn hàng vào Database (Bảng Orders, OrderDetails)
            // 2. Sau khi lưu xong thì xóa sạch Giỏ hàng (Clear Session Giỏ hàng)

            // Truyền tên và số điện thoại qua trang hoàn thành để chúc mừng khách hàng
            ViewBag.ClientName = fullName;
            ViewBag.Phone = phoneNumber;
            ViewBag.Payment = paymentMethod == "cod" ? "Thanh toán khi nhận hàng (COD)" : "Chuyển khoản ngân hàng";

            return View("OrderSuccess");
        }
    }
}