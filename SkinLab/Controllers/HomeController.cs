using SkinLab.Models.ViewModels;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;
using SkinLab.Models.DBContext;

namespace SkinLab.Controllers
{
    public class HomeController : Controller
    {
        private MyPhamStoreEntities db = new MyPhamStoreEntities();

        private string CleanProductName(string originalName)
        {
            if (string.IsNullOrEmpty(originalName)) return "";

            int index = originalName.IndexOf(" - ");

            if (index > 0)
            {
                return originalName.Substring(index + 3).Trim();
            }
            return originalName;
        }

        private string GetCategoryIcon(string name)
        {
            string icon;
            switch (name)
            {
                case "Sữa rửa mặt":
                    icon = "fa-tint";
                    break;
                case "Serum":
                    icon = "fa-flask";
                    break;
                case "Kem dưỡng":
                    icon = "fa-sun-o";
                    break;
                case "Toner":
                    icon = "fa-circle-o";
                    break;
                case "Mặt nạ":
                    icon = "fa-leaf";
                    break;
                default:
                    icon = "fa-star";
                    break;
            }
            return icon;
        }

        // =================================================================
        // GET: Home/Index (Trang chủ)
        // =================================================================
        public ActionResult Index()
        {
            ViewBag.Title = "Trang Chủ - SkinLab Beauty & Skin";

            // 🔥 SỬA LỖI NREF: Dùng toán tử Null-conditional hoặc COALESCE (?:)
            // 1.Lấy Sản phẩm nổi bật (Dựa trên số lượt mua hoặc lượt xem)
            var featuredProducts = db.Product
                .Include(p => p.Brand)
                .Include(p => p.ProductRanking)
                .Where(p => p.status == "Available")
                // KHẮC PHỤC LỖI: Sử dụng cách sắp xếp an toàn: (X != null ? X.Y : 0)
                .OrderByDescending(p => p.ProductRanking != null ? p.ProductRanking.purchases : 0)
                .Take(8) // Sửa lại thành 8 để có nhiều sản phẩm hơn trên View
                .ToList();

            // 2. Lấy Sản phẩm Flash Sale
            var flashSaleProducts = db.Product
                .Include(p => p.Brand)
                .Where(p => p.status == "Available" && p.costPrice != null && p.costPrice < p.price)
                .OrderByDescending(p => p.createdAt)
                .Take(6)
                .ToList();

            // 3. Lấy Thương hiệu nổi bật
            var featuredBrands = db.Brand.Take(4).ToList();

            // 4. Lấy Đánh giá gần đây (phải Include Account để lấy tên người dùng)
            var recentReviews = db.Review
                .Include(r => r.Account.UserProfile)
                .OrderByDescending(r => r.reviewDate)
                .Take(3)
                .ToList();

            // 5. Lấy Danh mục chính
            var categories = db.Category.Take(5).ToList();

            var viewModel = new HomeViewModel
            {
                MainCategory = categories.Select(c => new MainCategoryViewModel
                {
                    // LƯU Ý: Đã đồng bộ tên thuộc tính (PascalCase) trong View Model
                    categoryId = c.categoryId,
                    name = c.name,
                    IconClass = GetCategoryIcon(c.name)
                }).ToList(),

                FlashSaleProducts = flashSaleProducts,
                FeaturedBrands = featuredBrands,
                FeaturedProducts = featuredProducts,
                RecentReviews = recentReviews
            };

            return View(viewModel);
        }

        // =================================================================
        // GET: Home/About
        // =================================================================
        public ActionResult About()
        {
            ViewBag.Title = "Giới Thiệu";

            // 1. Lấy TOP 2 Sản phẩm bán chạy nhất (Đã sửa lỗi sắp xếp an toàn)
            var featuredProducts = db.Product
                .Include(p => p.Brand)
                .Include(p => p.ProductRanking)
                .Where(p => p.status == "Available")
                .OrderByDescending(p => p.ProductRanking != null ? p.ProductRanking.purchases : 0) // Sửa lỗi NREF
                .Take(2)
                .ToList();

            // 2. Map dữ liệu vào AboutViewModel
            var viewModel = new AboutViewModel
            {
                FeaturedProducts = featuredProducts
            };

            return View(viewModel);
        }

        // Action cho trang Liên hệ (Contact)
        public ActionResult Contact()
        {
            ViewBag.Title = "Liên Hệ";
            return View();
        }

        // GET: Home/Blog
        public ActionResult Blog()
        {
            ViewBag.Title = "Blog Làm Đẹp";
            return View(); // Trả về Views/Home/Blog.cshtml
        }

        // =================================================================
        // GET: Home/BlogDetail/5 (Chi tiết bài viết)
        // =================================================================
        public ActionResult BlogDetail(int? id)
        {
            // Xử lý nếu ID là null (ví dụ: trả về 404 hoặc Redirect)
            if (id == null)
            {
                return RedirectToAction("Blog"); // Hoặc return HttpNotFound();
            }

            // 1. Tải bài viết chính
            // Sử dụng id.Value vì chúng ta đã kiểm tra null
            var blog = db.Blog
                .Include(b => b.Account)
                .Include(b => b.BlogCategory)
                .SingleOrDefault(b => b.blogId == id.Value && b.status == "Approved"); // Sử dụng id.Value

            if (blog == null)
            {
                return HttpNotFound();
            }

            // 2. Lấy 3 bài viết gợi ý ngẫu nhiên (loại trừ bài viết hiện tại)
            var relatedBlogs = db.Blog
                .Where(b => b.status == "Approved" && b.blogId != id)
                .OrderBy(b => Guid.NewGuid()) // Sắp xếp ngẫu nhiên
                .Take(3)
                .ToList();

            // 3. Map sang ViewModel để truyền dữ liệu đầy đủ
            var viewModel = new BlogDetailViewModel
            {
                Blog = blog,
                AuthorName = blog.Account.UserProfile.FirstOrDefault()?.name ?? blog.Account.username,
                RelatedBlogs = relatedBlogs.Select(b => new BlogVM
                {
                    BlogId = b.blogId,
                    Title = b.title,
                    Summary = b.content.Length > 150 ? b.content.Substring(0, 150) + "..." : b.content,
                    ImageUrl = b.imageUrl
                }).ToList()
            };

            ViewBag.Title = blog.title;
            return View(viewModel); // Trả về Views/Home/BlogDetail.cshtml
        }

        // GET: Home/Lookbook
        public ActionResult Lookbook()
        {
            ViewBag.Title = "Lookbook & Gợi Ý";
            var lookbooks = db.Lookbook
                .Include(lb => lb.Product)
                .Where(lb => lb.status == "Active")
                .OrderByDescending(lb => lb.createdDate)
                .ToList();

            return View(lookbooks); // Trả về Views/Home/Lookbook.cshtml
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                db.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}