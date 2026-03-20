using SkinLab.Filters;
using SkinLab.Models; // Entity Models
using System.Linq;
using System.Web.Mvc;
using SkinLab.Models.ViewModels;
using System.Data.Entity;
using System;
using System.Collections.Generic;
using SkinLab.Models.DBContext;

namespace SkinLab.Areas.Admin.Controllers
{
    // Đảm bảo tên Controller khớp với Route Admin (ví dụ: DashboardController)
    [AuthorizeAdmin]
    public class DashboardController : Controller
    {
        private MyPhamStoreEntities db = new MyPhamStoreEntities();

        // Ánh xạ Order Entity sang OrderVM (Giữ nguyên)
        private OrderVM MapToOrderVM(Order order)
        {
            if (order == null) return null;

            return new OrderVM
            {
                orderId = order.orderId,
                CustomerName = order.Account?.UserProfile?.FirstOrDefault()?.name ?? order.Account?.username,
                createdAt = order.orderDate,
                totalAmount = order.totalAmount,
                status = order.status
            };
        }

        // Ánh xạ Product Entity sang ProductVM (SỬ DỤNG PASCALCASE)
        private ProductVM MapToProductVM(Product p)
        {
            return new ProductVM
            {
                ProductId = p.productId,
                Name = p.name,
                ImageUrl = p.imageUrl,
                Stock = p.stock,
                BrandName = p.Brand?.brandName
            };
        }

        // =================================================================
        // GET: Admin/Dashboard/Index
        // =================================================================
        public ActionResult Index()
        {
            DateTime endDate = DateTime.Today.AddDays(1);
            DateTime startDate = endDate.AddDays(-7);

            // 1. Tính toán KPIs (30 ngày)
            var kpiStartDate = endDate.AddDays(-30);
            var completedOrdersForKPI = db.Order
                .Where(o => o.orderDate >= kpiStartDate && (o.status == "Delivered" || o.status == "Paid"))
                .ToList();

            decimal totalRevenue = completedOrdersForKPI.Sum(o => o.totalAmount ?? 0);
            int totalOrders = completedOrdersForKPI.Count;
            int totalCustomers = db.Account.Count(a => a.role == "Customer");
            int totalProducts = db.Product.Count();

            // 2. Lấy dữ liệu Doanh thu theo ngày (7 ngày gần nhất)
            var revenueDataQuery = db.Order
                .Where(o => o.orderDate >= startDate && o.orderDate < endDate && (o.status == "Delivered" || o.status == "Paid"))
                .GroupBy(o => DbFunctions.TruncateTime(o.orderDate))
                .Select(g => new
                {
                    Date = g.Key,
                    Value = g.Sum(o => o.totalAmount ?? 0)
                })
                .OrderBy(c => c.Date)
                .ToList();

            var revenueData = revenueDataQuery
                .Select(r => new ChartDataVM
                {
                    Date = r.Date.Value.ToString("dd/MM"),
                    Value = r.Value
                })
                .ToList();

            var revenueByDate = FillMissingDates(startDate, revenueData);


            // 3. Sản phẩm bán chạy nhất
            var topProductsQuery = db.OrderDetail
                .Where(od => od.Order.orderDate >= kpiStartDate && (od.Order.status == "Delivered" || od.Order.status == "Paid"))
                .GroupBy(od => od.productId)
                .Select(g => new { ProductId = g.Key, TotalQuantity = g.Sum(x => x.quantity) })
                .OrderByDescending(x => x.TotalQuantity)
                .Take(5)
                .Join(db.Product.Include(p => p.Brand),
                      top => top.ProductId,
                      p => p.productId,
                      (top, p) => p)
                .ToList();

            var topProducts = topProductsQuery.Select(p => MapToProductVM(p)).ToList();


            // 4. Đơn hàng gần đây nhất
            var recentOrders = db.Order
                .Include(o => o.Account.UserProfile)
                .OrderByDescending(o => o.orderDate)
                .Take(5)
                .ToList()
                .Select(o => MapToOrderVM(o))
                .ToList();

            // 5. Sản phẩm tồn kho thấp
            var lowStockProductsQuery = db.Product
                .Include(p => p.Brand)
                .Where(p => p.stock < 10 && p.status == "Available")
                .OrderBy(p => p.stock)
                .Take(5)
                .ToList();

            var lowStockProducts = lowStockProductsQuery.Select(p => MapToProductVM(p)).ToList();

            // 6. Bài viết mới nhất
            var recentBlogs = db.Blog
                .Where(b => b.status == "Approved")
                .OrderByDescending(b => b.createdAt)
                .Take(3)
                .ToList()
                .Select(b => new BlogVM
                {
                    title = b.title,
                    createdAt = b.createdAt,
                    imageUrl = b.imageUrl
                })
                .ToList();


            // 7. Tổng hợp vào DashboardVM
            var viewModel = new DashboardVM
            {
                TotalRevenue = totalRevenue,
                TotalOrders = totalOrders,
                TotalCustomers = totalCustomers,
                TotalProducts = totalProducts,
                RevenueByDate = revenueByDate,
                TopProducts = topProducts,
                RecentOrders = recentOrders,
                LowStockProducts = lowStockProducts,
                RecentBlogs = recentBlogs
            };

            return View(viewModel);
        }

        // Hàm hỗ trợ điền các ngày thiếu trong 7 ngày
        private List<ChartDataVM> FillMissingDates(DateTime start, List<ChartDataVM> data)
        {
            var filledData = new List<ChartDataVM>();
            var existingDates = data.ToDictionary(d => d.Date);

            for (int i = 0; i < 7; i++)
            {
                var date = start.AddDays(i);
                string dateKey = date.ToString("dd/MM");

                if (existingDates.ContainsKey(dateKey))
                {
                    filledData.Add(existingDates[dateKey]);
                }
                else
                {
                    filledData.Add(new ChartDataVM { Date = dateKey, Value = 0 });
                }
            }
            return filledData.OrderBy(d => d.Date).ToList();
        }
    }
}