using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace WebsiteBanHang.Models
{
    public class Order
    {
        [Key]
        public int Id { get; set; }
        public string CustomerEmail { get; set; } // Dùng để lọc lịch sử theo người dùng đang đăng nhập
        public string FullName { get; set; }
        public string PhoneNumber { get; set; }
        public string Address { get; set; }
        public string Note { get; set; }
        public string PaymentMethod { get; set; }
        public decimal TotalAmount { get; set; }
        public DateTime OrderDate { get; set; } = DateTime.Now;
        public string Status { get; set; } = "Đang chờ xác nhận"; // Trạng thái xử lý giống trên UI của bạn

        // Liên kết với bảng chi tiết đơn hàng
        public List<OrderDetail> OrderDetails { get; set; } = new List<OrderDetail>();
    }
}