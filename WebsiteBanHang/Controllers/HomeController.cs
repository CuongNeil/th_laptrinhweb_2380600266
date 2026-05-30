using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;
using WebsiteBanHang.Models;

namespace WebsiteBanHang.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        public IActionResult News()
        {
            return View();
        }

        public IActionResult DetailNews(int id)
        {
            // Truy?n id bài vi?t qua ViewBag ?? View hi?n th? ?úng n?i dung t??ng ?ng
            ViewBag.NewsId = id;
            return View();
        }

        // Action x? lý cho trang Liên h?
        public IActionResult Contact()
        {
            return View();
        }
        public HomeController(ILogger<HomeController> logger)
        {
            _logger = logger;
        }

        public IActionResult Index()
        {
            return View();
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
