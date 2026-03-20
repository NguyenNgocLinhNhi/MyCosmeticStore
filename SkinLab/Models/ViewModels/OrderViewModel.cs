using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using System.ComponentModel.DataAnnotations;

namespace SkinLab.Models.ViewModels
{
    public class OrderViewModel
    {
        // Thông tin Đơn hàng (Header/Summary)
        public decimal Subtotal { get; set; }
        public decimal ShippingFee { get; set; }
        public decimal FinalTotal => Subtotal + ShippingFee;

        // Thông tin Khách hàng và Giao hàng
        public string CustomerName { get; set; }
        public string ShippingAddress { get; set; }
        public string CustomerPhone { get; set; }

        [Required(ErrorMessage = "Vui lòng chọn phương thức thanh toán.")]
        [Display(Name = "Phương thức thanh toán")]
        public string PaymentMethod { get; set; } // Ví dụ: COD, CreditCard

        // Danh sách các sản phẩm trong đơn hàng
        public List<CartItemViewModel> Items { get; set; }
    }
}