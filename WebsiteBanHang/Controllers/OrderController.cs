using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using WebsiteBanHang.Models;
using WebsiteBanHang.Helpers;

namespace WebsiteBanHang.Controllers
{
    [Authorize]
    public class OrderController : Controller
    {
        private readonly WebBHDbContext _context;

        public OrderController(WebBHDbContext context)
        {
            _context = context;
        }

        // GET: /Order/Checkout
        [HttpGet]
        public async Task<IActionResult> Checkout()
        {
            var email = User.Identity?.Name ?? string.Empty;

            var cart = await _context.CartItems
                .Include(c => c.Product)
                .Where(c => c.CustomerEmail == email)
                .Select(c => new CartItem
                {
                    ProductId = c.ProductId,
                    ProductName = c.Product != null ? c.Product.Name : "",
                    Price = c.Product != null ? c.Product.Price : 0,
                    ImageUrl = (c.Product != null && c.Product.ImageUrl != null) ? c.Product.ImageUrl : "/images/default.jpg",
                    Quantity = c.Quantity
                }).ToListAsync();

            if (!cart.Any()) return RedirectToAction("Index", "Cart");

            decimal totalAmount = cart.Sum(item => item.TotalPrice);
            string? appliedVoucherCode = HttpContext.Session.GetString("AppliedVoucherCode");
            decimal discountAmount = HttpContext.Session.GetObjectFromJson<decimal>("DiscountAmount");

            decimal finalAmount = totalAmount - discountAmount;
            if (finalAmount < 0) finalAmount = 0;

            ViewBag.CartItems = cart;
            ViewBag.TotalAmount = totalAmount;
            ViewBag.AppliedVoucherCode = appliedVoucherCode;
            ViewBag.DiscountAmount = discountAmount;
            ViewBag.FinalAmount = finalAmount;

            return View();
        }

        // POST: /Order/ProcessCheckout
        [HttpPost]
        public async Task<IActionResult> ProcessCheckout(string fullName, string phoneNumber, string address, string paymentMethod, string note)
        {
            var email = User.Identity?.Name ?? string.Empty;

            if (string.IsNullOrEmpty(email))
            {
                return RedirectToPage("/Account/Login", new { area = "Identity" });
            }

            var dbCartItems = await _context.CartItems
                .Include(c => c.Product)
                .Where(c => c.CustomerEmail == email)
                .ToListAsync();

            if (!dbCartItems.Any()) return RedirectToAction("Index", "Cart");

            decimal baseTotal = dbCartItems.Sum(item => (item.Product != null ? item.Product.Price : 0) * item.Quantity);
            decimal discountAmount = HttpContext.Session.GetObjectFromJson<decimal>("DiscountAmount");
            decimal finalTotal = baseTotal - discountAmount;
            if (finalTotal < 0) finalTotal = 0;

            bool isBankTransfer = (paymentMethod != "cod");

            var order = new Order
            {
                CustomerEmail = email,
                FullName = fullName,
                PhoneNumber = phoneNumber,
                Address = address,
                Note = note,
                PaymentMethod = isBankTransfer ? "Chuyển khoản ngân hàng" : "Thanh toán khi nhận hàng (COD)",
                TotalAmount = finalTotal,
                OrderDate = DateTime.Now,
                Status = "Đã xác nhận" // Thiết lập trạng thái ban đầu mặc định cho Timeline
            };

            _context.Orders.Add(order);
            await _context.SaveChangesAsync();

            foreach (var item in dbCartItems)
            {
                var detail = new OrderDetail
                {
                    OrderId = order.Id,
                    ProductId = item.ProductId,
                    ProductName = item.Product != null ? item.Product.Name : "Sản phẩm",
                    ImageUrl = item.Product?.ImageUrl ?? "/images/default.jpg",
                    Price = item.Product != null ? item.Product.Price : 0,
                    Quantity = item.Quantity
                };
                _context.OrderDetails.Add(detail);
            }
            await _context.SaveChangesAsync();

            _context.CartItems.RemoveRange(dbCartItems);
            await _context.SaveChangesAsync();

            HttpContext.Session.Remove("AppliedVoucherCode");
            HttpContext.Session.Remove("DiscountAmount");

            if (isBankTransfer)
            {
                return View("TransferPayment", order);
            }
            else
            {
                ViewBag.ClientName = fullName;
                ViewBag.Phone = phoneNumber;
                ViewBag.Payment = order.PaymentMethod;
                return View("OrderSuccess");
            }
        }

        // GET: /Order/History
        [HttpGet]
        public async Task<IActionResult> History()
        {
            var email = User.Identity?.Name ?? string.Empty;

            if (string.IsNullOrEmpty(email))
            {
                return RedirectToPage("/Account/Login", new { area = "Identity" });
            }

            var orders = await _context.Orders
                .Include(o => o.OrderDetails)
                .Where(o => o.CustomerEmail == email)
                .OrderByDescending(o => o.OrderDate)
                .ToListAsync();

            // Mô phỏng thông tin Thành viên chuyên nghiệp (Có thể kết nối bảng Users sau)
            ViewBag.MemberRank = "Vàng";
            ViewBag.RewardPoints = 1250;

            return View(orders);
        }

        // GET: /Order/Details/{id} -> CHỨC NĂNG XEM CHI TIẾT ĐƠN HÀNG VÀ TIMELINE
        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var email = User.Identity?.Name ?? string.Empty;

            var order = await _context.Orders
                .Include(o => o.OrderDetails)
                .FirstOrDefaultAsync(o => o.Id == id && o.CustomerEmail == email);

            if (order == null)
            {
                return NotFound();
            }

            return View(order);
        }

        // POST: /Order/ReOrder -> TÍNH NĂNG ĐẶT LẠI (THÊM NHANH VÀO GIỎ HÀNG)
        [HttpPost]
        public async Task<IActionResult> ReOrder(int orderId)
        {
            var email = User.Identity?.Name ?? string.Empty;
            if (string.IsNullOrEmpty(email)) return Unauthorized();

            // Tìm chi tiết các sản phẩm của đơn hàng cũ
            var oldDetails = await _context.OrderDetails
                .Where(d => d.OrderId == orderId)
                .ToListAsync();

            if (oldDetails != null && oldDetails.Any())
            {
                foreach (var item in oldDetails)
                {
                    // Kiểm tra sản phẩm cũ đã tồn tại trong giỏ hàng hiện tại chưa
                    var existingCartItem = await _context.CartItems
                        .FirstOrDefaultAsync(c => c.CustomerEmail == email && c.ProductId == item.ProductId);

                    if (existingCartItem != null)
                    {
                        existingCartItem.Quantity += item.Quantity;
                    }
                    else
                    {
                        var newCartItem = new CartItem
                        {
                            CustomerEmail = email,
                            ProductId = item.ProductId,
                            Quantity = item.Quantity
                        };
                        _context.CartItems.Add(newCartItem);
                    }
                }
                await _context.SaveChangesAsync();
            }

            // Chuyển hướng thẳng đến trang giỏ hàng để kiểm tra đơn hàng và thanh toán
            return RedirectToAction("Index", "Cart");
        }
    }
}