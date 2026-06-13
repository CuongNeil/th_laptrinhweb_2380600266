using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace WebsiteBanHang.Models
{
    public class CartItem
    {
        [Key]
        public int Id { get; set; }
        public int ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public string ImageUrl { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public int Quantity { get; set; }
        [Required]
        public string CustomerEmail { get; set; } = string.Empty;
        public decimal TotalPrice => Price * Quantity;
        [ForeignKey("ProductId")]
        public virtual Product? Product { get; set; }
    }
}
