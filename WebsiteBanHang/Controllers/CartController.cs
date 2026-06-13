using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using WebsiteBanHang.Models;
using WebsiteBanHang.Repositories;
using WebsiteBanHang.Helpers;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace WebsiteBanHang.Controllers
{
    [Authorize] // Ép đăng nhập để quản lý giỏ hàng theo tài khoản
    public class CartController : Controller
    {
        private readonly WebBHDbContext _context;
        private readonly IProductRepository _productRepository;

        public CartController(WebBHDbContext context, IProductRepository productRepository)
        {
            _context = context;
            _productRepository = productRepository;
        }

        // 1. Hiển thị trang giỏ hàng (Đọc từ DB, ánh xạ sang cấu trúc CartItem của bạn và tính tiền giảm giá)
        public async Task<IActionResult> Index()
        {
            var email = User.Identity?.Name ?? string.Empty;

            var cartItems = await _context.CartItems
                .Include(c => c.Product)
                .Where(c => c.CustomerEmail == email)
                .Select(c => new CartItem
                {
                    ProductId = c.ProductId,
                    ProductName = c.Product != null ? c.Product.Name : "Sản phẩm không tồn tại",
                    Price = c.Product != null ? c.Product.Price : 0,
                    ImageUrl = (c.Product != null && c.Product.ImageUrl != null) ? c.Product.ImageUrl : "/images/default.jpg",
                    Quantity = c.Quantity
                }).ToListAsync();

            decimal totalAmount = cartItems.Sum(item => item.TotalPrice);

            // Đọc thông tin Voucher từ Session (Nếu đã áp dụng thành công)
            decimal discountAmount = HttpContext.Session.GetObjectFromJson<decimal>("DiscountAmount");
            string appliedVoucher = HttpContext.Session.GetString("AppliedVoucherCode") ?? string.Empty;

            // Phòng trường hợp giỏ hàng trống hoặc thay đổi sản phẩm làm tổng tiền nhỏ hơn số tiền giảm
            if (discountAmount > totalAmount) discountAmount = totalAmount;

            ViewBag.TotalAmount = totalAmount;
            ViewBag.DiscountAmount = discountAmount;
            ViewBag.AppliedVoucherCode = appliedVoucher;
            ViewBag.FinalAmount = totalAmount - discountAmount;

            return View(cartItems);
        }

        // 2. Thêm sản phẩm vào giỏ hàng (Lưu trữ trực tiếp xuống Database)
        [HttpPost]
        public async Task<IActionResult> AddToCart(int productId, int quantity = 1)
        {
            var email = User.Identity?.Name ?? string.Empty;

            var product = await _productRepository.GetByIdAsync(productId);
            if (product == null) return NotFound();

            var cartItem = await _context.CartItems
                .FirstOrDefaultAsync(c => c.CustomerEmail == email && c.ProductId == productId);

            if (cartItem == null)
            {
                _context.CartItems.Add(new CartItem
                {
                    CustomerEmail = email,
                    ProductId = productId,
                    Quantity = quantity
                });
            }
            else
            {
                cartItem.Quantity += quantity;
            }

            await _context.SaveChangesAsync();

            // Reset Voucher khi giỏ hàng thay đổi để tránh lỗi điều kiện tối thiểu đơn hàng
            HttpContext.Session.Remove("AppliedVoucherCode");
            HttpContext.Session.Remove("DiscountAmount");

            return RedirectToAction("Index");
        }

        // 3. Cập nhật số lượng sản phẩm từ ô input (+ / -)
        [HttpPost]
        public async Task<IActionResult> UpdateQuantity(int productId, int quantity)
        {
            var email = User.Identity?.Name ?? string.Empty;
            var cartItem = await _context.CartItems
                .FirstOrDefaultAsync(c => c.CustomerEmail == email && c.ProductId == productId);

            if (cartItem != null)
            {
                if (quantity > 0)
                {
                    cartItem.Quantity = quantity;
                }
                else
                {
                    _context.CartItems.Remove(cartItem);
                }
                await _context.SaveChangesAsync();
            }

            // Reset Voucher khi giỏ hàng thay đổi
            HttpContext.Session.Remove("AppliedVoucherCode");
            HttpContext.Session.Remove("DiscountAmount");

            return RedirectToAction("Index");
        }

        // 4. Xóa sản phẩm khỏi giỏ hàng
        public async Task<IActionResult> RemoveFromCart(int productId)
        {
            var email = User.Identity?.Name ?? string.Empty;
            var cartItem = await _context.CartItems
                .FirstOrDefaultAsync(c => c.CustomerEmail == email && c.ProductId == productId);

            if (cartItem != null)
            {
                _context.CartItems.Remove(cartItem);
                await _context.SaveChangesAsync();
            }

            // Reset Voucher khi giỏ hàng thay đổi
            HttpContext.Session.Remove("AppliedVoucherCode");
            HttpContext.Session.Remove("DiscountAmount");

            return RedirectToAction("Index");
        }

        [HttpPost]
        public async Task<IActionResult> ApplyVoucher(string voucherCode)
        {
            if (string.IsNullOrEmpty(voucherCode))
            {
                TempData["VoucherError"] = "Vui lòng nhập mã giảm giá.";
                return RedirectToAction("Index");
            }

            var email = User.Identity?.Name ?? string.Empty;

            // Tính tổng tiền giỏ hàng từ Database
            var totalAmount = await _context.CartItems
                .Include(c => c.Product)
                .Where(c => c.CustomerEmail == email)
                .SumAsync(c => (c.Product != null ? c.Product.Price : 0) * c.Quantity);

            // Tìm Voucher hợp lệ trong Database
            var voucher = await _context.Vouchers
                .FirstOrDefaultAsync(v => v.Code == voucherCode.Trim() && v.IsActive);

            if (voucher == null || (voucher.ExpiryDate.HasValue && voucher.ExpiryDate < DateTime.Now))
            {
                TempData["VoucherError"] = "Mã giảm giá không chính xác hoặc đã hết hạn.";
                HttpContext.Session.Remove("AppliedVoucherCode");
                HttpContext.Session.Remove("DiscountAmount");
                return RedirectToAction("Index");
            }

            if (totalAmount < voucher.MinOrderAmount)
            {
                TempData["VoucherError"] = $"Đơn hàng tối thiểu từ {voucher.MinOrderAmount.ToString("#,##0")} đ mới áp dụng được mã này.";
                HttpContext.Session.Remove("AppliedVoucherCode");
                HttpContext.Session.Remove("DiscountAmount");
                return RedirectToAction("Index");
            }

            // Tính toán số tiền thực tế được khấu trừ
            decimal discountAmount = 0;
            if (voucher.DiscountType == "Percentage")
            {
                discountAmount = totalAmount * (voucher.DiscountValue / 100);
            }
            else
            {
                discountAmount = voucher.DiscountValue;
            }

            if (discountAmount > totalAmount) discountAmount = totalAmount;

            // Đưa thông tin giảm giá vào Session để chuẩn bị mang sang Checkout thanh toán
            HttpContext.Session.SetString("AppliedVoucherCode", voucher.Code);
            HttpContext.Session.SetObjectAsJson("DiscountAmount", discountAmount);

            TempData["VoucherSuccess"] = $"Áp dụng mã thành công! Bạn được giảm {discountAmount.ToString("#,##0")} đ";
            return RedirectToAction("Index");
        }
    }
}