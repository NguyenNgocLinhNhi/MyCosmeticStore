using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace SkinLab.Models.ViewModels
{
    public class OrderHistoryViewModel
    {
        public int OrderId { get; set; }
        public DateTime OrderDate { get; set; }
        public string Status { get; set; }
        public decimal TotalAmount { get; set; }
        public int TotalItems { get; set; }
        public string PaymentStatus { get; set; }
    }
}