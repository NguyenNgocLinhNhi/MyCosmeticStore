using SkinLab.Filters;
using SkinLab.Models;
using System.Linq;
using System.Web.Mvc;
using SkinLab.Models.ViewModels;
using System.Data.Entity;
using System;
using System.Collections.Generic;
using SkinLab.Models.DBContext;

namespace SkinLab.Areas.Admin.Controllers
{
    [AuthorizeAdmin]
    public class BlogAdminController : Controller
    {
        private MyPhamStoreEntities db = new MyPhamStoreEntities();

        // Hàm ánh xạ từ Entity Blog sang BlogVM
        private BlogVM MapToBlogVM(Blog blog)
        {
            if (blog == null) return null;

            string authorName = blog.Account?.UserProfile?.FirstOrDefault()?.name ?? blog.Account?.username ?? "N/A";

            string categoryNames = string.Join(", ",
                blog.BlogCategory
                    .Where(bc => bc != null)
                    .Select(bc => bc.name)
            );

            var currentCategoryIds = blog.BlogCategory.Select(bc => bc.blogCategoryId).ToList();

            return new BlogVM
            {
                blogId = blog.blogId,
                title = blog.title,
                content = blog.content,
                author = authorName,
                createdAt = blog.createdAt,
                imageUrl = blog.imageUrl,
                status = blog.status,
                CategoryNames = categoryNames,
                SelectedCategoryIds = currentCategoryIds
            };
        }

        // =================================================================
        // GET: Admin/BlogAdmin/Index (R: Danh sách bài viết)
        // =================================================================
        public ActionResult Index()
        {
            var blogs = db.Blog
                .Include(b => b.Account.UserProfile)
                .Include(b => b.BlogCategory)
                .OrderByDescending(b => b.createdAt)
                .ToList()
                .Select(b => MapToBlogVM(b))
                .ToList();

            return View(blogs);
        }

        // =================================================================
        // GET: Admin/BlogAdmin/Details/5 (R: Xem và duyệt bài viết)
        // =================================================================
        public ActionResult Details(int id)
        {
            var blogEntity = db.Blog
                .Include(b => b.Account.UserProfile)
                .Include(b => b.BlogCategory)
                .FirstOrDefault(b => b.blogId == id);

            if (blogEntity == null) return HttpNotFound();

            var blogVM = MapToBlogVM(blogEntity);
            return View(blogVM);
        }

        // =================================================================
        // GET: Admin/BlogAdmin/Create (C: Hiển thị form thêm mới)
        // =================================================================
        public ActionResult Create()
        {
            ViewBag.BlogCategories = db.BlogCategory.ToList();
            return View(new BlogVM());
        }

        // =================================================================
        // POST: Admin/BlogAdmin/Create (C: Xử lý lưu bài viết mới)
        // **** FIX CHUYỂN HƯỚNG VỀ INDEX ****
        // =================================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(BlogVM model, List<int> selectedCategories)
        {
            int currentUserId = 1;

            if (ModelState.IsValid)
            {
                var blogEntity = new Blog
                {
                    title = model.title,
                    content = model.content,
                    imageUrl = model.imageUrl,
                    authorId = currentUserId,
                    status = "Pending", // MẶC ĐỊNH CHỜ DUYỆT
                    createdAt = DateTime.Now,
                    updatedAt = DateTime.Now
                };

                db.Blog.Add(blogEntity);
                db.SaveChanges();

                // Xử lý mối quan hệ đa-đa
                if (selectedCategories != null && selectedCategories.Any())
                {
                    foreach (var catId in selectedCategories)
                    {
                        var blogCategory = db.BlogCategory.Find(catId);
                        if (blogCategory != null)
                        {
                            blogEntity.BlogCategory.Add(blogCategory);
                        }
                    }
                    db.SaveChanges();
                }

                // CHUYỂN HƯỚNG VỀ TRANG DANH SÁCH
                return RedirectToAction("Index");
            }

            ViewBag.BlogCategories = db.BlogCategory.ToList();
            return View(model);
        }

        // =================================================================
        // GET: Admin/BlogAdmin/Edit/5 (U: Hiển thị form chỉnh sửa)
        // =================================================================
        public ActionResult Edit(int id)
        {
            var blogEntity = db.Blog
                .Include(b => b.BlogCategory)
                .FirstOrDefault(b => b.blogId == id);

            if (blogEntity == null) return HttpNotFound();

            var blogVM = MapToBlogVM(blogEntity);
            ViewBag.BlogCategories = db.BlogCategory.ToList();

            return View(blogVM);
        }

        // =================================================================
        // POST: Admin/BlogAdmin/Edit/5 (U: Xử lý cập nhật)
        // =================================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit(BlogVM model, List<int> selectedCategories)
        {
            if (ModelState.IsValid)
            {
                var blogEntity = db.Blog.Include(b => b.BlogCategory).FirstOrDefault(b => b.blogId == model.blogId);
                if (blogEntity == null) return HttpNotFound();

                // Cập nhật các trường chính
                blogEntity.title = model.title;
                blogEntity.content = model.content;
                blogEntity.imageUrl = model.imageUrl;
                blogEntity.updatedAt = DateTime.Now;

                // Xử lý mối quan hệ đa-đa: Xóa cũ, thêm mới
                if (blogEntity.BlogCategory != null)
                {
                    blogEntity.BlogCategory.Clear();
                }
                else
                {
                    blogEntity.BlogCategory = new HashSet<BlogCategory>();
                }


                if (selectedCategories != null && selectedCategories.Any())
                {
                    foreach (var catId in selectedCategories)
                    {
                        var blogCategory = db.BlogCategory.Find(catId);
                        if (blogCategory != null)
                        {
                            blogEntity.BlogCategory.Add(blogCategory);
                        }
                    }
                }

                db.SaveChanges();

                // **** CHUYỂN HƯỚNG VỀ TRANG DANH SÁCH SAU KHI SỬA ****
                return RedirectToAction("Index");
            }

            ViewBag.BlogCategories = db.BlogCategory.ToList();
            return View(model);
        }

        // =================================================================
        // POST: Admin/BlogAdmin/Approve/5 (Duyệt bài viết)
        // **** CHUYỂN HƯỚNG VỀ INDEX ****
        // =================================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Approve(int id)
        {
            var blog = db.Blog.Find(id);
            if (blog != null)
            {
                blog.status = "Approved";
                blog.updatedAt = DateTime.Now;
                db.SaveChanges();
            }
            // CHUYỂN HƯỚNG VỀ TRANG DANH SÁCH
            return RedirectToAction("Index");
        }

        // =================================================================
        // POST: Admin/BlogAdmin/Reject/5 (Từ chối bài viết)
        // **** CHUYỂN HƯỚNG VỀ INDEX ****
        // =================================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Reject(int id)
        {
            var blog = db.Blog.Find(id);
            if (blog != null)
            {
                blog.status = "Rejected";
                blog.updatedAt = DateTime.Now;
                db.SaveChanges();
            }
            // CHUYỂN HƯỚNG VỀ TRANG DANH SÁCH
            return RedirectToAction("Index");
        }

        // =================================================================
        // POST: Admin/BlogAdmin/Delete/5 (D: Xóa bài viết)
        // =================================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Delete(int id)
        {
            var blog = db.Blog.Find(id);
            if (blog == null) return HttpNotFound();

            // XÓA CÁC BẢNG LIÊN QUAN TRƯỚC
            var notifications = db.Notification.Where(n => n.blogId == id).ToList();
            if (notifications.Any()) db.Notification.RemoveRange(notifications);

            db.Blog.Remove(blog);
            db.SaveChanges();

            return RedirectToAction("Index");
        }
    }
}   