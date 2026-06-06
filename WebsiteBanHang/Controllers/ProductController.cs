using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using WebsiteBanHang.Models;
using WebsiteBanHang.Repositories;

namespace ProjectName.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = SD.Role_Admin)]
    public class ProductController : Controller
    {
        private readonly IProductRepository _productRepository;
        private readonly ICategoryRepository _categoryRepository;

        public ProductController(IProductRepository productRepository, ICategoryRepository categoryRepository)
        {
            _productRepository = productRepository;
            _categoryRepository = categoryRepository;
        }

        // Hiển thị danh sách sản phẩm
        public async Task<IActionResult> Index(string searchString, int? categoryId)
        {
            // 1. LUÔN LUÔN LẤY ĐẦY ĐỦ TẤT CẢ DANH MỤC ĐỂ HIỂN THỊ TRÊN SIDEBAR TRÁI
            var allCategories = await _categoryRepository.GetAllAsync();
            ViewBag.CategoriesList = allCategories;

            // Lưu lại ID danh mục hiện tại để xử lý trạng thái Active
            ViewBag.CurrentCategoryId = categoryId;

            // 2. Lấy toàn bộ danh sách sản phẩm gốc ban đầu
            var products = await _productRepository.GetAllAsync();

            // 3. XỬ LÝ LOGIC ĐIỀU HƯỚNG (Không còn bị báo lỗi gạch đỏ ở đây nữa)
            if (categoryId.HasValue)
            {
                // Nếu nhấn vào danh mục bên trái: Lọc hoàn toàn theo CategoryId
                products = products.Where(p => p.CategoryId == categoryId.Value).ToList();

                // Xóa trắng từ khóa tìm kiếm trên thanh input để tránh xung đột trải nghiệm
                ViewBag.CurrentSearchString = null;
            }
            else if (!string.IsNullOrEmpty(searchString))
            {
                // Nếu gõ tìm kiếm trên Header: Lọc sản phẩm theo từ khóa
                ViewBag.CurrentSearchString = searchString;
                products = products.Where(p => p.Name != null &&
                                               p.Name.ToLower().Contains(searchString.ToLower()))
                                   .ToList();
            }

            // 4. Trả danh sách sản phẩm sau khi lọc về View
            return View(products);
        }

        // Hiển thị form thêm sản phẩm mới
        public async Task<IActionResult> Create()
        {
            var categories = await _categoryRepository.GetAllAsync();
            ViewBag.Categories = new SelectList(categories, "Id", "Name");
            return View();
        }

        // Xử lý thêm sản phẩm mới
        [HttpPost]
        public async Task<IActionResult> Create(Product product, IFormFile ImageFile) // ĐÃ ĐỔI THÀNH ImageFile
        {
            if (ModelState.IsValid)
            {
                if (ImageFile != null)
                {
                    product.ImageUrl = await SaveImage(ImageFile);
                }
                await _productRepository.AddAsync(product);
                return RedirectToAction(nameof(Index));
            }

            var categories = await _categoryRepository.GetAllAsync();
            ViewBag.Categories = new SelectList(categories, "Id", "Name");
            return View(product);
        }

        // Viết thêm hàm SaveImage (Đã cải tiến sinh tên ngẫu nhiên tránh trùng file)
        private async Task<string> SaveImage(IFormFile image)
        {
            // Tạo thư mục nếu chưa tồn tại
            var folderPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images");
            if (!Directory.Exists(folderPath))
            {
                Directory.CreateDirectory(folderPath);
            }

            // Sinh tên file ngẫu nhiên bằng Guid để không bị ghi đè khi trùng tên ảnh
            var fileName = Guid.NewGuid().ToString() + Path.GetExtension(image.FileName);
            var savePath = Path.Combine(folderPath, fileName);

            using (var fileStream = new FileStream(savePath, FileMode.Create))
            {
                await image.CopyToAsync(fileStream);
            }
            return "/images/" + fileName;
        }

        public async Task<IActionResult> Details(int id)
        {
            var product = await _productRepository.GetByIdAsync(id);
            if (product == null)
            {
                return NotFound();
            }
            return View(product);
        }

        // Hiển thị form cập nhật sản phẩm
        public async Task<IActionResult> Edit(int id)
        {
            var product = await _productRepository.GetByIdAsync(id);
            if (product == null)
            {
                return NotFound();
            }
            var categories = await _categoryRepository.GetAllAsync();
            ViewBag.Categories = new SelectList(categories, "Id", "Name", product.CategoryId);
            return View(product);
        }

        // Xử lý cập nhật sản phẩm
        [HttpPost]
        public async Task<IActionResult> Edit(int id, Product product, IFormFile ImageFile) // ĐÃ ĐỔI THÀNH ImageFile
        {
            ModelState.Remove("ImageUrl");
            if (id != product.Id)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                // Sử dụng AsNoTracking nếu dùng EF Core trực tiếp để tránh xung đột theo dõi thực thể
                var existingProduct = await _productRepository.GetByIdAsync(id);
                if (existingProduct == null)
                {
                    return NotFound();
                }

                // Kiểm tra file truyền từ form lên
                if (ImageFile == null)
                {
                    product.ImageUrl = existingProduct.ImageUrl; // Giữ lại ảnh cũ
                }
                else
                {
                    product.ImageUrl = await SaveImage(ImageFile); // Lưu ảnh mới
                }

                existingProduct.Name = product.Name;
                existingProduct.Price = product.Price;
                existingProduct.Description = product.Description;
                existingProduct.CategoryId = product.CategoryId;
                existingProduct.ImageUrl = product.ImageUrl;

                await _productRepository.UpdateAsync(existingProduct);
                return RedirectToAction(nameof(Index));
            }

            var categories = await _categoryRepository.GetAllAsync();
            ViewBag.Categories = new SelectList(categories, "Id", "Name", product.CategoryId);
            return View(product);
        }

        // Hiển thị form xác nhận xóa sản phẩm
        public async Task<IActionResult> Delete(int id)
        {
            var product = await _productRepository.GetByIdAsync(id);
            if (product == null)
            {
                return NotFound();
            }
            return View(product);
        }

        // Xử lý xóa sản phẩm
        [HttpPost, ActionName("DeleteConfirmed")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            await _productRepository.DeleteAsync(id);
            return RedirectToAction(nameof(Index));
        }
    }
}