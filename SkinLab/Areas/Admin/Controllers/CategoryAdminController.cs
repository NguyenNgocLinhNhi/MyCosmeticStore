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
    [AuthorizeAdmin]
    public class CategoryAdminController : Controller
    {
        private MyPhamStoreEntities db = new MyPhamStoreEntities();

        // Hàm ánh xạ từ Category Entity sang CategoryVM
        private CategoryVM MapToCategoryVM(Category category)
        {
            if (category == null) return null;

            return new CategoryVM
            {
                categoryId = category.categoryId,
                categoryName = category.name,
                description = category.description,
                // ĐÃ BỎ: createdAt = category.createdAt
            };
        }


        // =================================================================
        // GET: Admin/CategoryAdmin (READ: Danh sách danh mục)
        // =================================================================
        public ActionResult Index()
        {
            var categories = db.Category
                               .OrderBy(c => c.name)
                               .ToList()
                               .Select(c => MapToCategoryVM(c))
                               .ToList();

            return View(categories);
        }

        // =================================================================
        // GET: Admin/CategoryAdmin/Create (CREATE: Hiển thị form thêm mới)
        // =================================================================
        public ActionResult Create()
        {
            return View(new CategoryVM());
        }

        // =================================================================
        // POST: Admin/CategoryAdmin/Create (CREATE: Xử lý lưu danh mục mới)
        // =================================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(CategoryVM model)
        {
            if (string.IsNullOrWhiteSpace(model.categoryName))
            {
                ModelState.AddModelError("categoryName", "Tên danh mục không được để trống.");
            }

            if (ModelState.IsValid)
            {
                var categoryEntity = new Category
                {
                    name = model.categoryName,
                    description = model.description,
                    // BỎ: createdAt = DateTime.Now
                };

                db.Category.Add(categoryEntity);

                try
                {
                    db.SaveChanges();
                }
                catch (System.Data.Entity.Infrastructure.DbUpdateException ex)
                {
                    ModelState.AddModelError("", "Lỗi: Tên danh mục đã tồn tại. Vui lòng chọn tên khác.");
                    return View(model);
                }

                return RedirectToAction("Index");
            }

            return View(model);
        }

        // =================================================================
        // GET: Admin/CategoryAdmin/Edit/5 (UPDATE: Hiển thị form cập nhật)
        // =================================================================
        public ActionResult Edit(int id)
        {
            var categoryEntity = db.Category.Find(id);
            if (categoryEntity == null)
            {
                return HttpNotFound();
            }

            var categoryVM = MapToCategoryVM(categoryEntity);
            return View(categoryVM);
        }

        // =================================================================
        // POST: Admin/CategoryAdmin/Edit/5 (UPDATE: Xử lý cập nhật danh mục)
        // =================================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit(CategoryVM model)
        {
            if (string.IsNullOrWhiteSpace(model.categoryName))
            {
                ModelState.AddModelError("categoryName", "Tên danh mục không được để trống.");
            }

            if (ModelState.IsValid)
            {
                var existingCategory = db.Category.Find(model.categoryId);
                if (existingCategory == null) return HttpNotFound();

                existingCategory.name = model.categoryName;
                existingCategory.description = model.description;

                db.Entry(existingCategory).State = EntityState.Modified;

                try
                {
                    db.SaveChanges();
                }
                catch (System.Data.Entity.Infrastructure.DbUpdateException ex)
                {
                    ModelState.AddModelError("", "Lỗi: Tên danh mục đã tồn tại. Vui lòng chọn tên khác.");
                    return View(model);
                }

                return RedirectToAction("Index");
            }

            return View(model);
        }

        // =================================================================
        // GET: Admin/CategoryAdmin/Delete/5 (BƯỚC 1: Hiển thị form chuyển đổi)
        // =================================================================
        [HttpGet]
        public ActionResult Delete(int id)
        {
            var categoryToDelete = db.Category.Find(id);
            if (categoryToDelete == null) return HttpNotFound();

            var productsAffected = db.Product
                .Include(p => p.Brand)
                .Where(p => p.categoryId == id)
                .ToList();

            if (!productsAffected.Any())
            {
                // Nếu không có sản phẩm nào, chuyển thẳng sang xác nhận xóa
                return RedirectToAction("DeleteConfirmed", new { id = id });
            }

            // Lấy tất cả danh mục trừ danh mục đang xóa
            var availableCategories = db.Category
                .Where(c => c.categoryId != id)
                .OrderBy(c => c.name)
                .ToList();

            if (!availableCategories.Any())
            {
                // Xử lý trường hợp chỉ còn 1 danh mục, không thể chuyển đổi
                TempData["ErrorMessage"] = "Không thể xóa. Vui lòng thêm ít nhất một danh mục thay thế trước.";
                return RedirectToAction("Index");
            }

            var model = new CategorySwapVM
            {
                CategoryIdToDelete = id,
                CategoryName = categoryToDelete.name,
                ProductCount = productsAffected.Count,
                // Ánh xạ sản phẩm để hiển thị
                ProductsAffected = productsAffected.Select(p => new ProductVM
                {
                    ProductId = p.productId,
                    Name = p.name,
                    BrandName = p.Brand?.brandName
                }).ToList(),
                AvailableCategories = new SelectList(availableCategories, "categoryId", "name")
            };

            return View("DeleteSwap", model); // View cần tạo: DeleteSwap.cshtml
        }

        // =================================================================
        // POST: Admin/CategoryAdmin/DeleteConfirmed (BƯỚC 2: Xử lý chuyển đổi và xóa)
        // Đổi tên Action thành DeleteConfirmed để gọi trực tiếp khi không có sản phẩm
        // =================================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        [ActionName("Delete")] // Action này sẽ được gọi từ form POST trong DeleteSwap.cshtml
        public ActionResult DeleteConfirmed(CategorySwapVM model)
        {
            // Lấy lại danh mục để sử dụng trong trường hợp lỗi ModelState
            var categoryToReload = db.Category.Find(model.CategoryIdToDelete);

            // Nếu không có ID danh mục mới (bắt buộc phải có)
            if (model.NewCategoryId == null)
            {
                ModelState.AddModelError("NewCategoryId", "Vui lòng chọn danh mục thay thế.");
            }

            if (!ModelState.IsValid || model.NewCategoryId == null)
            {
                // Tải lại dữ liệu cho View DeleteSwap
                var productsAffected = db.Product.Include(p => p.Brand).Where(p => p.categoryId == model.CategoryIdToDelete).ToList();
                var availableCategories = db.Category.Where(c => c.categoryId != model.CategoryIdToDelete).OrderBy(c => c.name).ToList();

                model.CategoryName = categoryToReload?.name;
                model.ProductCount = productsAffected.Count;
                model.ProductsAffected = productsAffected.Select(p => new ProductVM
                {
                    ProductId = p.productId,
                    Name = p.name,
                    BrandName = p.Brand?.brandName
                }).ToList();
                model.AvailableCategories = new SelectList(availableCategories, "categoryId", "name", model.NewCategoryId);

                return View("DeleteSwap", model);
            }

            // 1. Chuyển đổi danh mục cho tất cả các sản phẩm
            var productsToUpdate = db.Product.Where(p => p.categoryId == model.CategoryIdToDelete).ToList();
            int productsMoved = productsToUpdate.Count;

            foreach (var product in productsToUpdate)
            {
                product.categoryId = model.NewCategoryId;
                db.Entry(product).State = EntityState.Modified;
            }

            // 2. Xóa danh mục cũ
            var categoryToDelete = db.Category.Find(model.CategoryIdToDelete); // Tải lại đối tượng cần xóa
            if (categoryToDelete != null)
            {
                db.Category.Remove(categoryToDelete);
            }

            // 3. Lưu thay đổi
            db.SaveChanges();
            TempData["SuccessMessage"] = $"✅ Đã chuyển {productsMoved} sản phẩm sang danh mục mới và xóa danh mục cũ '{categoryToReload?.name}' thành công!";

            return RedirectToAction("Index");
        }


        // Phương thức DeleteConfirmed để xử lý trường hợp không có sản phẩm
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteConfirmed(int id)
        {
            var category = db.Category.Find(id);
            if (category == null) return HttpNotFound();

            // Kiểm tra lại lần cuối, nếu có sản phẩm, chuyển hướng về form Swap
            if (db.Product.Any(p => p.categoryId == id))
            {
                return RedirectToAction("Delete", new { id = id });
            }

            // Tiến hành xóa nếu không có sản phẩm nào
            db.Category.Remove(category);
            db.SaveChanges();
            TempData["SuccessMessage"] = $"🗑️ Xóa danh mục '{category.name}' thành công!";

            return RedirectToAction("Index");
        }


        // Đảm bảo hàm Dispose vẫn nằm ở cuối Controller
        protected override void Dispose(bool disposing)
        {
            if (disposing)
                db.Dispose();
            base.Dispose(disposing);
        }   


    }
}