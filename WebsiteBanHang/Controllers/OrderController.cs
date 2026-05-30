using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using WebsiteBanHang.Models;
using WebsiteBanHang.Helpers;

namespace WebsiteBanHang.Controllers
{
    public class OrderController : Controller
    {
        private readonly WebBHDbContext _context;
        private const string CART_KEY = "ShopeeCart";

        public OrderController(WebBHDbContext context)
        {
            _context = context;
        }

        // GET: /Order/Checkout
        public IActionResult Checkout()
        {
            if (string.IsNullOrEmpty(HttpContext.Session.GetString("UserEmail")))
            {
                return RedirectToAction("Login", "Account");
            }

            var cart = HttpContext.Session.GetObjectFromJson<List<CartItem>>(CART_KEY) ?? new List<CartItem>();
            if (!cart.Any()) return RedirectToAction("Index", "Cart");

            ViewBag.CartItems = cart;
            ViewBag.TotalAmount = cart.Sum(item => item.Price * item.Quantity);
            return View();
        }

        // POST: /Order/ProcessCheckout -> LƯU ĐƠN HÀNG THẬT VÀO DB
        [HttpPost]
        public async Task<IActionResult> ProcessCheckout(string fullName, string phoneNumber, string address, string paymentMethod, string note)
        {
            var email = HttpContext.Session.GetString("UserEmail");
            if (string.IsNullOrEmpty(email)) return RedirectToAction("Login", "Account");

            var cart = HttpContext.Session.GetObjectFromJson<List<CartItem>>(CART_KEY) ?? new List<CartItem>();
            if (!cart.Any()) return RedirectToAction("Index", "Cart");

            // Xác định tên hiển thị phương thức thanh toán dựa vào value của thẻ Input trong Checkout HTML
            // (Trong code cũ: paymentMethod == "cod" thì chọn COD, ngược lại chọn Chuyển khoản)
            bool isBankTransfer = (paymentMethod != "cod");

            // 1. Tạo đối tượng đơn hàng và lưu vào cơ sở dữ liệu
            var order = new Order
            {
                CustomerEmail = email,
                FullName = fullName,
                PhoneNumber = phoneNumber,
                Address = address,
                Note = note,
                PaymentMethod = isBankTransfer ? "Chuyển khoản ngân hàng" : "Thanh toán khi nhận hàng (COD)",
                TotalAmount = cart.Sum(item => item.Price * item.Quantity),
                OrderDate = DateTime.Now
            };

            _context.Orders.Add(order);
            await _context.SaveChangesAsync();

            // 2. Lưu chi tiết sản phẩm của đơn hàng
            foreach (var item in cart)
            {
                var detail = new OrderDetail
                {
                    OrderId = order.Id,
                    ProductId = item.ProductId,
                    ProductName = item.ProductName,
                    ImageUrl = item.ImageUrl,
                    Price = item.Price,
                    Quantity = item.Quantity
                };
                _context.OrderDetails.Add(detail);
            }
            await _context.SaveChangesAsync();

            // Xóa sạch giỏ hàng hiện tại sau khi đã chốt đơn thành công
            HttpContext.Session.Remove(CART_KEY);
            HttpContext.Session.SetInt32("CartCount", 0);

            // ========================================================
            // ĐIỀU HƯỚNG THEO PHƯƠNG THỨC THANH TOÁN
            // ========================================================
            if (isBankTransfer)
            {
                // Nếu chọn chuyển khoản -> Trả về View quét mã QR kèm thông tin Đơn hàng vừa tạo
                return View("TransferPayment", order);
            }
            else
            {
                // Nếu chọn COD -> Trả về View đặt hàng thành công mặc định như cũ
                ViewBag.ClientName = fullName;
                ViewBag.Phone = phoneNumber;
                ViewBag.Payment = order.PaymentMethod;
                return View("OrderSuccess");
            }
        }

        // ========================================================
        // CHỨC NĂNG MỚI: XEM LỊCH SỬ ĐƠN HÀNG
        // ========================================================
        // GET: /Order/History
        public async Task<IActionResult> History()
        {
            var email = HttpContext.Session.GetString("UserEmail");
            if (string.IsNullOrEmpty(email))
            {
                return RedirectToAction("Login", "Account");
            }

            // Lấy danh sách đơn hàng kèm chi tiết sản phẩm của User đó, xếp đơn mới nhất lên đầu
            var orders = await _context.Orders
                .Include(o => o.OrderDetails)
                .Where(o => o.CustomerEmail == email)
                .OrderByDescending(o => o.OrderDate)
                .ToListAsync();

            return View(orders);
        }
    }
}