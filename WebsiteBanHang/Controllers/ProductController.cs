using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using WebsiteBanHang.Models;
using WebsiteBanHang.Repositories;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace WebsiteBanHang.Controllers
{
    public class ProductController : Controller
    {
        private readonly IProductRepository _productRepository;
        private readonly ICategoryRepository _categoryRepository;

        public ProductController(IProductRepository productRepository, ICategoryRepository categoryRepository)
        {
            _productRepository = productRepository;
            _categoryRepository = categoryRepository;
        }

        // GET: ProductController
        // SỬA: Thêm tham số lọc categoryId và sắp xếp sortBy (mặc định là pho-bien)
        // GET: ProductController
        // CẬP NHẬT: Thêm tham số searchString để xử lý tìm kiếm
        public ActionResult Index(int? categoryId = null, string sortBy = "pho-bien", string searchString = "")
        {
            if (string.IsNullOrEmpty(HttpContext.Session.GetString("UserEmail")))
            {
                return RedirectToAction("Login", "Account");
            }
            // 1. Lấy toàn bộ danh sách sản phẩm
            var products = _productRepository.GetAll();

            // 2. Thực hiện TÌM KIẾM nếu người dùng có nhập từ khóa
            if (!string.IsNullOrEmpty(searchString))
            {
                // Tìm các sản phẩm có tên chứa từ khóa (không phân biệt chữ hoa/thường)
                products = products.Where(p => p.Name.Contains(searchString, StringComparison.OrdinalIgnoreCase));

                // Lưu lại từ khóa vào ViewBag để hiển thị lại trên ô tìm kiếm nếu muốn
                ViewBag.CurrentSearchString = searchString;
            }

            // 3. Thực hiện Lọc theo danh mục nếu có chọn
            if (categoryId.HasValue)
            {
                products = products.Where(p => p.CategoryId == categoryId.Value);
            }

            // 4. Thực hiện Sắp xếp dữ liệu bằng LINQ
            switch (sortBy.ToLower())
            {
                case "moi-nhat":
                    products = products.OrderByDescending(p => p.Id);
                    break;
                case "ban-chay":
                    products = products.OrderByDescending(p => p.Price);
                    break;
                case "pho-bien":
                default:
                    products = products.OrderBy(p => p.Id);
                    break;
            }

            ViewBag.CurrentCategoryId = categoryId;
            ViewBag.CurrentSortBy = sortBy;
            ViewBag.Categories = _categoryRepository.GetAllCategories();

            return View(products);
        }

        // GET: ProductController/Details/5
        public ActionResult Details(int id)
        {
            var product = _productRepository.GetById(id);
            if (product == null)
            {
                return NotFound();
            }
            return View(product);
        }

        // GET: ProductController/Create
        public ActionResult Create()
        {
            var categories = _categoryRepository.GetAllCategories();
            ViewBag.Categories = new SelectList(categories, "Id", "Name");
            return View();
        }

        // POST: ProductController/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Product product, IFormFile imageUrl, List<IFormFile> imageUrls)
        {
            try
            {
                if (imageUrl != null)
                {
                    // Lưu hình ảnh đại diện
                    product.ImageUrl = await SaveImage(imageUrl);
                }
                if (imageUrls != null && imageUrls.Count > 0)
                {
                    product.ImageUrls = new List<string>();
                    foreach (var file in imageUrls)
                    {
                        // Lưu các hình ảnh khác
                        product.ImageUrls.Add(await SaveImage(file));
                    }
                }
                _productRepository.Add(product);
                return RedirectToAction("Index");
            }
            catch
            {
                // Khi lỗi, phải load lại danh sách dropdown danh mục kẻo View bị crash lỗi null
                var categories = _categoryRepository.GetAllCategories();
                ViewBag.Categories = new SelectList(categories, "Id", "Name");
                return View(product);
            }
        }

        // GET: ProductController/Edit/5
        public ActionResult Edit(int id)
        {
            var product = _productRepository.GetById(id);
            if (product == null)
            {
                return NotFound();
            }

            // BỔ SUNG: Load danh sách danh mục để trang Edit chọn theo tên thay vì nhập số ID
            var categories = _categoryRepository.GetAllCategories();
            ViewBag.Categories = new SelectList(categories, "Id", "Name", product.CategoryId);

            return View(product);
        }

        // POST: ProductController/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(Product product, IFormFile imageInput, List<IFormFile> imageInputs)
        {
            try
            {
                // Xử lý ảnh đại diện mới nếu có chọn thay đổi
                if (imageInput != null)
                {
                    product.ImageUrl = await SaveImage(imageInput);
                }

                _productRepository.Update(product);
                return RedirectToAction("Index");
            }
            catch
            {
                var categories = _categoryRepository.GetAllCategories();
                ViewBag.Categories = new SelectList(categories, "Id", "Name", product.CategoryId);
                return View(product);
            }
        }

        // GET: ProductController/Delete/5
        public ActionResult Delete(int id)
        {
            var product = _productRepository.GetById(id);
            if (product == null)
            {
                return NotFound();
            }
            return View(product);
        }

        // POST: ProductController/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Delete(int id, IFormCollection collection)
        {
            try
            {
                _productRepository.Delete(id);
                return RedirectToAction("Index");
            }
            catch
            {
                return View();
            }
        }

        // SỬA: Xóa bỏ [HttpPost] ở phương thức Private vì nó không phải là Action công khai
        private async Task<string> SaveImage(IFormFile image)
        {
            var savePath = Path.Combine("wwwroot/images", image.FileName);
            using (var fileStream = new FileStream(savePath, FileMode.Create))
            {
                await image.CopyToAsync(fileStream);
            }
            return "/images/" + image.FileName;
        }
    }
}