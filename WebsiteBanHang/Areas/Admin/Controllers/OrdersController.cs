using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Text;
using System.Globalization;
using WebsiteBanHang.Models;

namespace WebsiteBanHang.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class OrdersController : Controller
    {
        private readonly WebBHDbContext _context;

        public OrdersController(WebBHDbContext context) => _context = context;

        // Dashboard quản lý đơn hàng với bộ lọc
        public async Task<IActionResult> Index(string status, string search)
        {
            var orders = _context.Orders.AsQueryable();

            // 1. Dữ liệu cho các thẻ KPI
            ViewBag.TotalRevenue = _context.Orders.Sum(o => o.TotalAmount);
            ViewBag.TotalOrders = _context.Orders.Count();

            // 2. Dữ liệu cho biểu đồ (7 ngày qua)
            var last7Days = Enumerable.Range(0, 7).Select(i => DateTime.Now.Date.AddDays(-i)).Reverse();
            var chartData = last7Days.Select(d => new {
                Date = d.ToString("dd/MM"),
                Total = _context.Orders.Where(o => o.OrderDate.Date == d).Sum(o => o.TotalAmount)
            }).ToList();
            ViewBag.ChartData = chartData;

            // 3. Dữ liệu cho bảng đơn hàng
            if (!string.IsNullOrEmpty(status)) orders = orders.Where(o => o.Status == status);
            if (!string.IsNullOrEmpty(search)) orders = orders.Where(o => o.FullName.Contains(search));

            return View(await orders.OrderByDescending(o => o.OrderDate).ToListAsync());
        }

        // Cập nhật trạng thái bằng Ajax
        [HttpPost]
        public async Task<IActionResult> UpdateStatus(int id, string status)
        {
            var order = await _context.Orders.FindAsync(id);
            if (order == null) return NotFound();
            order.Status = status;
            await _context.SaveChangesAsync();
            return Ok();
        }

        // Xuất file CSV (Đơn giản và hiệu quả)
        public async Task<IActionResult> ExportExcel()
        {
            var orders = await _context.Orders.ToListAsync();
            var sb = new StringBuilder();
            sb.AppendLine("ID,Khach Hang,SDT,Tong Tien,Ngay Dat,Trang Thai");
            foreach (var o in orders)
                sb.AppendLine($"{o.Id},{o.FullName},{o.PhoneNumber},{o.TotalAmount},{o.OrderDate:dd/MM/yyyy},{o.Status}");

            return File(Encoding.UTF8.GetBytes(sb.ToString()), "text/csv", "DonHang.csv");
        }

        // Dashboard Doanh thu
        public async Task<IActionResult> Dashboard()
        {
            var orders = await _context.Orders.ToListAsync();
            ViewBag.TotalRevenue = orders.Sum(o => o.TotalAmount);
            ViewBag.TotalOrders = orders.Count;
            ViewBag.AvgOrder = orders.Count > 0 ? orders.Average(o => o.TotalAmount) : 0;

            // Lấy dữ liệu biểu đồ 7 ngày gần nhất
            var last7Days = Enumerable.Range(0, 7).Select(i => DateTime.Now.Date.AddDays(-i)).Reverse();
            var chartData = last7Days.Select(d => new {
                Date = d.ToString("dd/MM"),
                Total = orders.Where(o => o.OrderDate.Date == d).Sum(o => o.TotalAmount)
            }).ToList();

            return View(chartData);
        }
    }
}