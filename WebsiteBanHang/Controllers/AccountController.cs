using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;

namespace WebsiteBanHang.Controllers
{
    public class AccountController : Controller
    {
        // GET: /Account/Login
        public IActionResult Login()
        {
            return View();
        }

        // POST: Xử lý Đăng nhập dữ liệu thô
        [HttpPost]
        public IActionResult Login(string email, string password)
        {
            // Đây là logic kiểm tra giả lập (Sau này bạn sẽ check trong Cơ sở dữ liệu)
            if (email == "admin@shopviet.com" && password == "123456")
            {
                // Lưu trạng thái đăng nhập vào Session
                HttpContext.Session.SetString("UserEmail", email);
                return RedirectToAction("Index", "Product");
            }

            ViewBag.Error = "Tài khoản hoặc mật khẩu không chính xác!";
            return View();
        }

        // GET: /Account/Register
        public IActionResult Register()
        {
            return View();
        }

        // GET: /Account/Logout
        public IActionResult Logout()
        {
            HttpContext.Session.Remove("UserEmail");
            return RedirectToAction("Login");
        }
    }
}