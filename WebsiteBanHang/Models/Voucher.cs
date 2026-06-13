using System;
using System.ComponentModel.DataAnnotations;

namespace WebsiteBanHang.Models
{
    public class Voucher
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [StringLength(50)]
        public string Code { get; set; } = string.Empty; // Ví dụ: GIAM20K, LOCPHAT

        [Required]
        public string Description { get; set; } = string.Empty; // Mô tả voucher

        [Required]
        public string DiscountType { get; set; } = "Amount"; // "Amount" (Số tiền cố định) hoặc "Percentage" (%)

        [Required]
        public decimal DiscountValue { get; set; } // Giá trị giảm (Ví dụ: 20000 hoặc 10 cho 10%)

        public decimal MinOrderAmount { get; set; } = 0; // Điều kiện đơn hàng tối thiểu để áp dụng

        public DateTime? ExpiryDate { get; set; } // Ngày hết hạn

        public bool IsActive { get; set; } = true; // Trạng thái kích hoạt
    }
}