using SkinLab.Filters;
using SkinLab.Models;
using System.Linq;
using System.Web.Mvc;
using SkinLab.Models.ViewModels;
using System.Data.Entity;
using System;
using System.Collections.Generic;
using SkinLab.Models.DBContext; // Cần thiết nếu dùng các hàm List

namespace SkinLab.Areas.Admin.Controllers
{
    [AuthorizeAdmin]
    public class BrandAdminController : Controller
    {
        private MyPhamStoreEntities db = new MyPhamStoreEntities();

        // Hàm ánh xạ từ Brand Entity sang BrandVM
        private BrandVM MapToBrandVM(Brand brand)
        {
            if (brand == null) return null;

            return new BrandVM
            {
                brandId = brand.brandId,
                brandName = brand.brandName,
                description = brand.description,
                country = brand.country // Ánh xạ country
            };
        }

        // =================================================================
        // GET: Admin/BrandAdmin (READ: Danh sách thương hiệu)
        // =================================================================
        public ActionResult Index()
        {
            var brands = db.Brand
                           .OrderBy(b => b.brandName)
                           .ToList()
                           .Select(b => MapToBrandVM(b))
                           .ToList();

            return View(brands);
        }

        // =================================================================
        // GET: Admin/BrandAdmin/Create (CREATE: Hiển thị form thêm mới)
        // =================================================================
        public ActionResult Create()
        {
            return View(new BrandVM());
        }

        // =================================================================
        // POST: Admin/BrandAdmin/Create (CREATE: Xử lý lưu thương hiệu mới)
        // =================================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(BrandVM model)
        {
            // THÊM VALIDATION Tên thương hiệu
            if (string.IsNullOrWhiteSpace(model.brandName))
            {
                ModelState.AddModelError("brandName", "Tên thương hiệu không được để trống.");
            }

            if (ModelState.IsValid)
            {
                var brandEntity = new Brand
                {
                    brandName = model.brandName,
                    description = model.description,
                    country = model.country
                };

                db.Brand.Add(brandEntity);

                try
                {
                    db.SaveChanges();
                }
                catch (System.Data.Entity.Infrastructure.DbUpdateException ex)
                {
                    // Lỗi phổ biến: Vi phạm UNIQUE constraint (Tên thương hiệu trùng)
                    ModelState.AddModelError("", "Lỗi: Tên thương hiệu đã tồn tại. Vui lòng chọn tên khác.");
                    return View(model);
                }

                return RedirectToAction("Index");
            }

            return View(model);
        }

        // =================================================================
        // GET: Admin/BrandAdmin/Edit/5 (UPDATE: Hiển thị form cập nhật)
        // =================================================================
        public ActionResult Edit(int id)
        {
            var brandEntity = db.Brand.Find(id);
            if (brandEntity == null)
            {
                return HttpNotFound();
            }

            var brandVM = MapToBrandVM(brandEntity);
            return View(brandVM);
        }

        // =================================================================
        // POST: Admin/BrandAdmin/Edit/5 (UPDATE: Xử lý cập nhật thương hiệu)
        // =================================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit(BrandVM model)
        {
            // THÊM VALIDATION Tên thương hiệu
            if (string.IsNullOrWhiteSpace(model.brandName))
            {
                ModelState.AddModelError("brandName", "Tên thương hiệu không được để trống.");
            }

            if (ModelState.IsValid)
            {
                var existingBrand = db.Brand.Find(model.brandId);
                if (existingBrand == null) return HttpNotFound();

                existingBrand.brandName = model.brandName;
                existingBrand.description = model.description;
                existingBrand.country = model.country;

                db.Entry(existingBrand).State = EntityState.Modified;

                try
                {
                    db.SaveChanges();
                }
                catch (System.Data.Entity.Infrastructure.DbUpdateException ex)
                {
                    // Lỗi phổ biến: Vi phạm UNIQUE constraint (Tên thương hiệu trùng)
                    ModelState.AddModelError("", "Lỗi: Tên thương hiệu đã tồn tại. Vui lòng chọn tên khác.");
                    return View(model);
                }

                return RedirectToAction("Index");
            }

            return View(model);
        }

        // =================================================================
        // POST: Admin/BrandAdmin/Delete/5 (DELETE: Xử lý xóa thương hiệu)
        // =================================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Delete(int id)
        {
            var brand = db.Brand.Find(id);
            if (brand == null) return HttpNotFound();

            // Xử lý ràng buộc khóa ngoại (Kiểm tra xem có sản phẩm liên quan không)
            if (db.Product.Any(p => p.brandId == id))
            {
                // Không thể xóa nếu còn sản phẩm liên quan
                return RedirectToAction("Index");
            }

            db.Brand.Remove(brand);
            db.SaveChanges();

            return RedirectToAction("Index");
        }
    }
}