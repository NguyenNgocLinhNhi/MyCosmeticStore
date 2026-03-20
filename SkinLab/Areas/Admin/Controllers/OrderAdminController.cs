using SkinLab.Filters;
using SkinLab.Models;
using SkinLab.Models.DBContext;
using SkinLab.Models.ViewModels;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Text;
using System.Web.Mvc;

namespace SkinLab.Areas.Admin.Controllers
{
    [AuthorizeAdmin]
    public class OrderAdminController : Controller
    {
        private MyPhamStoreEntities db = new MyPhamStoreEntities();

        // ------------------ ÁNH XẠ ENTITY → VIEWMODEL ------------------
        private OrderVM MapToOrderVM(Order order)
        {
            if (order == null) return null;

            var userProfile = order.Account?.UserProfile?.FirstOrDefault();

            return new OrderVM
            {
                orderId = order.orderId,
                CustomerName = userProfile?.name,
                CustomerPhone = userProfile?.phone,
                CustomerEmail = order.Account?.email,
                ShippingAddress = order.shippingAddress,
                createdAt = order.orderDate,
                totalAmount = order.totalAmount,
                status = order.status,
                Details = order.OrderDetail.Select(od => new OrderDetailVM
                {
                    orderDetailId = od.orderDetailId,
                    orderId = od.orderId,
                    productId = od.productId,
                    quantity = od.quantity,
                    price = od.unitPrice,
                    ProductName = od.Product?.name,
                    ImageUrl = od.Product?.imageUrl
                }).ToList()
            };
        }

        // ------------------ DANH SÁCH + TÌM KIẾM ------------------
        public ActionResult Index(string search)
        {
            // Lấy danh sách đơn hàng
            var query = db.Order
                .Include(o => o.Account)
                .Include("Account.UserProfile")
                .AsQueryable();

            // Nếu có nhập mã đơn hàng
            if (!string.IsNullOrEmpty(search))
            {
                // Tìm theo orderId (mã đơn hàng)
                if (int.TryParse(search, out int orderId))
                {
                    query = query.Where(o => o.orderId == orderId);
                }
                else
                {
                    // Nếu người dùng nhập chữ (phòng trường hợp lỡ gõ), không trả kết quả
                    query = query.Where(o => false);
                }
            }

            var orders = query
                .OrderByDescending(o => o.orderDate)
                .ToList()
                .Select(o => new OrderVM
                {
                    orderId = o.orderId,
                    CustomerName = o.Account?.UserProfile?.FirstOrDefault()?.name,
                    createdAt = o.orderDate,
                    totalAmount = o.totalAmount,
                    status = o.status
                })
                .ToList();

            ViewBag.Search = search;
            ViewBag.SuccessMessage = TempData["SuccessMessage"];
            return View(orders);
        }

        // ------------------ CHI TIẾT ------------------
        public ActionResult Details(int id)
        {
            var orderEntity = db.Order
                .Include(o => o.Account)
                .Include("Account.UserProfile")
                .Include(o => o.OrderDetail)
                .Include("OrderDetail.Product")
                .FirstOrDefault(o => o.orderId == id);

            if (orderEntity == null) return HttpNotFound();

            var orderVM = MapToOrderVM(orderEntity);
            return View(orderVM);
        }

        // ------------------ CHỈNH SỬA ------------------
        public ActionResult Edit(int id)
        {
            var orderEntity = db.Order
                .Include(o => o.Account)
                .Include("Account.UserProfile")
                .Include(o => o.OrderDetail)
                .Include("OrderDetail.Product")
                .FirstOrDefault(o => o.orderId == id);

            if (orderEntity == null) return HttpNotFound();

            var orderVM = MapToOrderVM(orderEntity);
            return View(orderVM);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit(OrderVM model)
        {
            var statusMap = new Dictionary<string, string>
            {
                { "Đang chờ xử lý", "Pending" },
                { "Đã xác nhận", "Paid" },
                { "Đang giao hàng", "Shipped" },
                { "Đã giao hàng", "Delivered" },
                { "Đã hủy", "Cancelled" }
            };

            string dbStatus = statusMap.ContainsKey(model.status) ? statusMap[model.status] : model.status;

            var orderEntity = db.Order.Find(model.orderId);
            if (orderEntity == null) return HttpNotFound();

            orderEntity.status = dbStatus;
            db.SaveChanges();

            TempData["SuccessMessage"] = "✅ Cập nhật đơn hàng thành công!";
            return RedirectToAction("Index");
        }

        // ------------------ XUẤT CSV ------------------
        public ActionResult ExportCSV()
        {
            var orders = db.Order.Include(o => o.Account).Include("Account.UserProfile").ToList();

            var sb = new StringBuilder();
            sb.AppendLine("Mã đơn hàng,Khách hàng,Email,Ngày đặt,Tổng tiền,Trạng thái");

            foreach (var o in orders)
            {
                var name = o.Account?.UserProfile?.FirstOrDefault()?.name ?? "";
                var email = o.Account?.email ?? "";
                sb.AppendLine($"{o.orderId},\"{name}\",\"{email}\",{o.orderDate:yyyy-MM-dd},{o.totalAmount},\"{o.status}\"");
            }

            var bytes = Encoding.UTF8.GetBytes(sb.ToString());
            return File(bytes, "text/csv", "DanhSachDonHang.csv");
        }
    }
}
