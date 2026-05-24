using WebsiteBanHang.Models;

namespace WebsiteBanHang.Repositories
{
    public class MockProductRepository : IProductRepository
    {
        private readonly List<Product> _products;
        public MockProductRepository()
        {
            // Tạo một số dữ liệu mẫu
            _products = new List<Product>
            {
            new Product {
                    Id = 1,
                    Name = "iPhone 15 Pro Max 256GB - Chính hãng VN/A",
                    Price = 29990000,
                    Description = "Thiết kế titan bền bỉ, chip A17 Pro mạnh mẽ vượt trội, hệ thống camera chuyên nghiệp.",
                    ImageUrl = "/images/iphone15.jpg",
                    CategoryId = 1
                },
                new Product {
                    Id = 2,
                    Name = "Samsung Galaxy S24 Ultra 5G 12GB/256GB",
                    Price = 26990000,
                    Description = "Tích hợp quyền năng Galaxy AI, camera chống rung 200MP, bút S Pen đa nhiệm.",
                    ImageUrl = "/images/s24ultra.jpg",
                    CategoryId = 1
                },
                new Product {
                    Id = 3,
                    Name = "Laptop ASUS ROG Strix G16 G614JU",
                    Price = 31490000,
                    Description = "Laptop gaming cấu hình khủng Core i7, card đồ họa RTX 4050 chiến mượt mọi tựa game AAA.",
                    ImageUrl = "/images/rog-strix.jpg",
                    CategoryId = 2
                },
                new Product {
                    Id = 4,
                    Name = "MacBook Air 13 inch M2 (8GB RAM / 256GB SSD)",
                    Price = 24490000,
                    Description = "Thiết kế siêu mỏng nhẹ thời thượng, pin sử dụng lên đến 18 tiếng liên tục.",
                    ImageUrl = "/images/macbookm2.jpg",
                    CategoryId = 2
                },
                new Product {
                    Id = 5,
                    Name = "Áo Khoác Hoodie Unisex Nỉ Bông Hàn Quốc",
                    Price = 189000,
                    Description = "Chất vải nỉ bông dày dặn, ấm áp, form rộng chuẩn trend phong cách trẻ trung năng động.",
                    ImageUrl = "/images/hoodie.jpg",
                    CategoryId = 3
                },
                new Product {
                    Id = 6,
                    Name = "Giày Thể Thao Nam Nữ Sneaker Chuẩn Cực Êm",
                    Price = 450000,
                    Description = "Giày đi êm chân, thoáng khí, phù hợp cho mọi hoạt động chạy bộ, đi học hay đi làm.",
                    ImageUrl = "/images/sneaker.jpg",
                    CategoryId = 3
                }
            };
        }
        public IEnumerable<Product> GetAll()
        {
            return _products;
        }
        public Product GetById(int id)
        {
            return _products.FirstOrDefault(p => p.Id == id);
        }
        public void Add(Product product)
        {
            product.Id = _products.Max(p => p.Id) + 1;
            _products.Add(product);
        }
        public void Update(Product product)
        {
            var index = _products.FindIndex(p => p.Id == product.Id);
            if (index != -1)
            {
                _products[index] = product;
            }
        }
        public void Delete(int id)
        {
            var product = _products.FirstOrDefault(p => p.Id == id);
            if (product != null)
            {
                _products.Remove(product);
            }
        }
    }
}
