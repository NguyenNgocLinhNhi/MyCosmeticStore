using SkinLab.Filters;
using SkinLab.Models; // Entity Models
using System.Linq;
using System.Web.Mvc;
using SkinLab.Models.ViewModels;
using System.Data.Entity;
using System.Collections.Generic;
using System.Text;
using System;
using SkinLab.Models.DBContext;

namespace SkinLab.Areas.Admin.Controllers
{
    [AuthorizeAdmin]
    public class AccountAdminController : Controller
    {
        private MyPhamStoreEntities db = new MyPhamStoreEntities();

        // ------------------ HÀM HỖ TRỢ DỊCH TRẠNG THÁI ------------------
        private string TranslateOrderStatus(string status)
        {
            switch (status)
            {
                case "Pending": return "Chờ xử lý";
                case "Paid": return "Đã thanh toán";
                case "Shipped": return "Đang giao hàng";
                case "Delivered": return "Đã giao hàng";
                case "Cancelled": return "Đã hủy";
                default: return "Không xác định";
            }
        }

        // ------------------ ÁNH XẠ ACCOUNT → ACCOUNTVM ------------------
        private AccountVM MapToAccountVM(Account account)
        {
            if (account == null) return null;

            var profile = account.UserProfile.FirstOrDefault();

            return new AccountVM
            {
                accountId = account.accountId,
                username = account.username,
                email = account.email,
                role = account.role,
                status = account.status,
                createdAt = account.createdAt,
                CustomerName = profile?.name,
                CustomerPhone = profile?.phone,
                CustomerAddress = profile?.address,
                CustomerBirthDate = profile?.birthDate
            };
        }

        // ------------------ ÁNH XẠ ORDER → ORDERVM ------------------
        private OrderVM MapToOrderVM(Order order)
        {
            if (order == null) return null;

            return new OrderVM
            {
                orderId = order.orderId,
                createdAt = order.orderDate,
                totalAmount = order.totalAmount,
                // Dịch trạng thái sang tiếng Việt tại Controller
                status = TranslateOrderStatus(order.status),
                Details = order.OrderDetail.Select(od => new OrderDetailVM
                {
                    ProductName = od.Product?.name,
                    quantity = od.quantity,
                    // Giả định đơn giá là unitPrice
                    price = od.unitPrice
                }).ToList()
            };
        }

        // =================================================================
        // GET: Admin/AccountAdmin (Danh sách khách hàng + TÌM KIẾM)
        // =================================================================
        public ActionResult Index(string search)
        {
            var query = db.Account
                .Include(a => a.UserProfile)
                .Where(a => a.role == "Customer");

            // 🔍 Nếu có tìm kiếm theo tên hoặc email
            if (!string.IsNullOrEmpty(search))
            {
                string lowerSearch = search.ToLower();
                query = query.Where(a =>
                    a.username.ToLower().Contains(lowerSearch) ||
                    a.email.ToLower().Contains(lowerSearch) ||
                    a.UserProfile.Any(p => p.name.ToLower().Contains(lowerSearch))
                );
            }

            var customers = query
                .OrderByDescending(a => a.createdAt)
                .ToList()
                .Select(a => MapToAccountVM(a))
                .ToList();

            ViewBag.Search = search;
            ViewBag.SuccessMessage = TempData["SuccessMessage"];
            return View(customers);
        }

        // =================================================================
        // GET: Admin/AccountAdmin/Details/5
        // =================================================================
        public ActionResult Details(int id)
        {
            var accountEntity = db.Account
                .Include(a => a.UserProfile)
                .FirstOrDefault(a => a.accountId == id && a.role == "Customer");

            if (accountEntity == null)
                return HttpNotFound();

            var customerVM = MapToAccountVM(accountEntity);
            return View(customerVM);
        }

        // =================================================================
        // GET: Admin/AccountAdmin/OrderHistory/5 (Lịch sử mua hàng)
        // =================================================================
        public ActionResult OrderHistory(int id)
        {
            var accountEntity = db.Account
                .Include(a => a.UserProfile)
                .FirstOrDefault(a => a.accountId == id && a.role == "Customer");

            if (accountEntity == null)
                return HttpNotFound();

            var customerVM = MapToAccountVM(accountEntity);

            var orderEntities = db.Order
                .Include(o => o.OrderDetail)
                .Include("OrderDetail.Product")
                .Where(o => o.accountId == id)
                .OrderByDescending(o => o.orderDate)
                .ToList();

            var ordersVM = orderEntities.Select(o => MapToOrderVM(o)).ToList();

            // Tính tổng doanh thu (chỉ tính đơn hàng đã giao/thanh toán)
            decimal totalRevenue = orderEntities
                .Where(o => o.status == "Paid" || o.status == "Delivered")
                .Sum(o => o.totalAmount ?? 0);

            ViewBag.Customer = customerVM;
            ViewBag.TotalRevenue = totalRevenue;

            return View(ordersVM);
        }

        // =================================================================
        // XUẤT CSV DANH SÁCH KHÁCH HÀNG
        // =================================================================
        public ActionResult ExportCSV()
        {
            var customers = db.Account
                .Include(a => a.UserProfile)
                .Where(a => a.role == "Customer")
                .ToList();

            var sb = new StringBuilder();
            sb.AppendLine("Mã KH,Họ tên,Email,Số điện thoại,Địa chỉ,Ngày tạo,Tình trạng");

            foreach (var c in customers)
            {
                var p = c.UserProfile.FirstOrDefault();
                var name = p?.name ?? "";
                var phone = p?.phone ?? "";
                var address = p?.address ?? "";
                var status = c.status ?? "";
                var date = c.createdAt?.ToString("yyyy-MM-dd") ?? "";

                // Đảm bảo các trường chứa dấu phẩy hoặc ký tự đặc biệt được đặt trong dấu nháy kép
                sb.AppendLine($"{c.accountId},\"{name}\",\"{c.email}\",\"{phone}\",\"{address}\",{date},\"{status}\"");
            }

            var bytes = Encoding.UTF8.GetBytes(sb.ToString());
            return File(bytes, "text/csv", "DanhSachKhachHang.csv");
        }
    }
}