using SkinLab.Filters;
using SkinLab.Models; // Entity Models
using System.Linq;
using System.Web.Mvc;
using System.Data.Entity;
using System;
using System.Text;
using SkinLab.Models.DBContext;

namespace SkinLab.Areas.Admin.Controllers
{
    [AuthorizeAdmin]
    public class DiscountAdminController : Controller
    {
        private MyPhamStoreEntities db = new MyPhamStoreEntities();

        // =================================================================
        // GET: Admin/DiscountAdmin (READ: Danh sách mã khuyến mãi)
        // =================================================================
        public ActionResult Index()
        {
            var discountCodes = db.DiscountCode
                                  .OrderByDescending(d => d.startDate)
                                  .ToList();

            if (TempData["SuccessMessage"] != null)
                ViewBag.SuccessMessage = TempData["SuccessMessage"].ToString();

            return View(discountCodes);
        }

        // =================================================================
        // GET: Admin/DiscountAdmin/Create (CREATE - GET)
        // =================================================================
        public ActionResult Create()
        {
            var model = new DiscountCode
            {
                startDate = DateTime.Today, // Đảm bảo dùng DateTime.Today cho kiểu DATE SQL
                endDate = DateTime.Today.AddMonths(1),
                minOrderAmount = 0,
                discountPercent = 0,
                status = "Hoạt động"
            };
            return View(model);
        }

        // =================================================================
        // POST: Admin/DiscountAdmin/Create (CREATE - POST)
        // =================================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(DiscountCode model)
        {
            if (ModelState.IsValid)
            {
                if (model.startDate > model.endDate)
                {
                    ModelState.AddModelError("endDate", "Ngày kết thúc phải sau ngày bắt đầu.");
                    return View(model);
                }

                // Xử lý lỗi UNIQUE constraint (code đã tồn tại)
                try
                {
                    db.DiscountCode.Add(model);
                    db.SaveChanges();
                }
                catch (System.Data.Entity.Infrastructure.DbUpdateException ex)
                {
                    // Kiểm tra lỗi nếu mã code đã tồn tại
                    ModelState.AddModelError("code", "Mã giảm giá này đã tồn tại trong hệ thống.");
                    return View(model);
                }

                TempData["SuccessMessage"] = "✅ Thêm mã khuyến mãi thành công!";
                return RedirectToAction("Index");
            }

            return View(model);
        }

        // =================================================================
        // GET: Admin/DiscountAdmin/Edit/5 (UPDATE - GET)
        // =================================================================
        public ActionResult Edit(int id)
        {
            var discountCode = db.DiscountCode.Find(id);
            if (discountCode == null)
            {
                return HttpNotFound();
            }
            return View(discountCode);
        }

        // =================================================================
        // POST: Admin/DiscountAdmin/Edit/5 (UPDATE - POST)
        // =================================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit(DiscountCode model)
        {
            if (ModelState.IsValid)
            {
                if (model.startDate > model.endDate)
                {
                    ModelState.AddModelError("endDate", "Ngày kết thúc phải sau ngày bắt đầu.");
                    return View(model);
                }

                // Tránh lỗi "Tracking" khi Entity Framework bị nhầm lẫn
                var existing = db.DiscountCode.Find(model.discountCodeId);
                if (existing == null) return HttpNotFound();

                existing.code = model.code;
                existing.description = model.description;
                existing.discountPercent = model.discountPercent;
                existing.minOrderAmount = model.minOrderAmount;
                existing.startDate = model.startDate;
                existing.endDate = model.endDate;
                existing.status = model.status;

                try
                {
                    db.SaveChanges();
                }
                catch (System.Data.Entity.Infrastructure.DbUpdateException ex)
                {
                    // Lỗi phổ biến: Code bị trùng khi cố gắng sửa
                    ModelState.AddModelError("code", "Mã giảm giá này đã được sử dụng bởi một bản ghi khác.");
                    return View(model);
                }

                TempData["SuccessMessage"] = "✅ Cập nhật mã khuyến mãi thành công!";
                return RedirectToAction("Index");
            }

            return View(model);
        }

        // =================================================================
        // POST: Admin/DiscountAdmin/Delete/5 (DELETE: Xử lý xóa)
        // =================================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Delete(int id)
        {
            var discountCode = db.DiscountCode.Find(id);
            if (discountCode == null) return HttpNotFound();

            // XÓA RÀNG BUỘC KHÓA NGOẠI: Cần xóa VoucherUsageHistory trước (ON DELETE NO ACTION)
            var usageHistory = db.VoucherUsageHistory.Where(v => v.discountCodeId == id).ToList();
            if (usageHistory.Any())
            {
                db.VoucherUsageHistory.RemoveRange(usageHistory);
            }

            // Đảm bảo cột discountCodeId trong bảng Order được set thành NULL
            var ordersUsingCode = db.Order.Where(o => o.discountCodeId == id).ToList();
            if (ordersUsingCode.Any())
            {
                foreach (var order in ordersUsingCode)
                {
                    order.discountCodeId = null;
                }
            }

            try
            {
                db.DiscountCode.Remove(discountCode);
                db.SaveChanges(); // Lệnh xóa SQL được thực thi
            }
            catch (System.Data.Entity.Infrastructure.DbUpdateException ex)
            {
                TempData["ErrorMessage"] = "Lỗi hệ thống: Không thể xóa mã khuyến mãi.";
                return RedirectToAction("Index");
            }

            TempData["SuccessMessage"] = "🗑️ Xóa mã khuyến mãi thành công!";
            return RedirectToAction("Index");
        }
    }
}