using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace SkinLab.Models.ViewModels
{
    public class OrderDetailsViewModel
    {
        public int OrderId { get; set; }
        public DateTime OrderDate { get; set; }
        public string Status { get; set; }
        public string PaymentStatus { get; set; }
        public decimal TotalAmount { get; set; }
        public decimal ShippingFee { get; set; }

        // Thông tin Khách hàng
        public string CustomerName { get; set; }
        public string ShippingAddress { get; set; }
        public string CustomerPhone { get; set; }

        // Thông tin Shipper (Nếu có)
        public string ShipperName { get; set; }
        public string ShipperPhone { get; set; }

        // Chi tiết các sản phẩm trong đơn hàng
        public List<OrderDetailItem> Items { get; set; }
    }

    public class OrderDetailItem
    {
        public string ProductName { get; set; }
        public string BrandName { get; set; }
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal LineTotal => Quantity * UnitPrice;
        public string ImageUrl { get; set; }
    }
}