using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using System.Threading.Tasks;
using WebsiteBanHang.Models;

namespace WebsiteBanHang.Controllers
{
    public class AccountController : Controller
    {
        // Khai báo kết nối Database Context
        private readonly WebBHDbContext _context;

        // Inject Database vào Controller thông qua Constructor
        public AccountController(WebBHDbContext context)
        {
            _context = context;
        }

        // ========================================================
        // 1. CHỨC NĂNG ĐĂNG NHẬP
        // ========================================================

        // GET: /Account/Login
        [HttpGet]
        public IActionResult Login()
        {
            return View();
        }

        // POST: Xử lý Đăng nhập từ Database thật
        [HttpPost]
        public async Task<IActionResult> Login(string email, string password)
        {
            if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
            {
                ViewBag.Error = "Vui lòng nhập đầy đủ email và mật khẩu!";
                return View();
            }

            // Tìm tài khoản khớp cả email và mật khẩu trong bảng Accounts
            var user = await _context.Accounts
                .FirstOrDefaultAsync(a => a.Email == email && a.Password == password);

            if (user != null)
            {
                // Đăng nhập đúng -> Lưu trạng thái vào Session để hiển thị ở Header
                HttpContext.Session.SetString("UserEmail", user.Email);
                return RedirectToAction("Index", "Product");
            }

            // Đăng nhập sai
            ViewBag.Error = "Tài khoản hoặc mật khẩu không chính xác!";
            return View();
        }

        // ========================================================
        // 2. CHỨC NĂNG ĐĂNG KÝ
        // ========================================================

        // GET: /Account/Register
        [HttpGet]
        public IActionResult Register()
        {
            return View();
        }

        // POST: Xử lý Đăng ký dữ liệu và lưu vào database
        [HttpPost]
        public async Task<IActionResult> Register(Account model)
        {
            if (ModelState.IsValid)
            {
                // Kiểm tra xem email này đã từng được ai đăng ký trước đó chưa
                var emailExists = await _context.Accounts.AnyAsync(a => a.Email == model.Email);
                if (emailExists)
                {
                    // Trả về lỗi trực tiếp cho ô nhập liệu Email trên giao diện
                    ModelState.AddModelError("Email", "Email này đã được sử dụng bởi một tài khoản khác!");
                    return View(model);
                }

                // Nếu chưa tồn tại, tiến hành thêm mới vào Database
                _context.Accounts.Add(model);
                await _context.SaveChangesAsync();

                // Đăng ký thành công -> Chuyển hướng sang trang Đăng nhập để khách vào lại
                return RedirectToAction("Login");
            }

            // Nếu dữ liệu form không hợp lệ (ví dụ thiếu trường bắt buộc), trả lại giao diện kèm thông báo lỗi
            return View(model);
        }

        // ========================================================
        // 3. CHỨC NĂNG ĐĂNG XUẤT
        // ========================================================

        // GET: /Account/Logout
        public IActionResult Logout()
        {
            // Xóa session đăng nhập
            HttpContext.Session.Remove("UserEmail");
            return RedirectToAction("Login");
        }
    }
}