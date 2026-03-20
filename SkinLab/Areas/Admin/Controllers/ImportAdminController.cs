using SkinLab.Filters;
using SkinLab.Models;
using System.Linq;
using System.Web.Mvc;
using System.Data.Entity;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Data.SqlClient;
using Newtonsoft.Json;
using SkinLab.Models.ViewModels;
using SkinLab.Models.DBContext; // SỬ DỤNG CÁC VIEW MODELS ĐÃ ĐỊNH NGHĨA

namespace SkinLab.Areas.Admin.Controllers
{
    // BỘ LỌC TÙY CHỈNH ĐỂ KHẮC PHỤC LỖI ĐỊNH DẠNG DECIMAL
    public class CultureFilter : ActionFilterAttribute
    {
        public override void OnActionExecuting(ActionExecutingContext filterContext)
        {
            var culture = CultureInfo.InvariantCulture;
            System.Threading.Thread.CurrentThread.CurrentCulture = culture;
            System.Threading.Thread.CurrentThread.CurrentUICulture = culture;
            base.OnActionExecuting(filterContext);
        }
    }

    [AuthorizeAdmin]
    public class ImportAdminController : Controller
    {
        private readonly MyPhamStoreEntities db = new MyPhamStoreEntities();

        // Hàm phụ trợ: Lấy ID của nhân viên/admin đang đăng nhập
        private int GetCurrentStaffId()
        {
            // Đây là logic giả định, bạn nên dùng User.Identity.Name để tìm accountId thực tế
            return db.Account.FirstOrDefault(a => a.role == "Admin" || a.role == "Staff")?.accountId ?? 1;
        }

        // Hàm phụ trợ để tải DropdownList
        private void LoadDropdowns(int? supplierId = null)
        {
            ViewBag.Suppliers = new SelectList(db.Supplier, "supplierId", "supplierName", supplierId);

            ViewBag.Products = db.Product.Select(p => new SelectListItem
            {
                Value = p.productId.ToString(),
                Text = p.productId + " - " + p.name + " (Tồn: " + p.stock + ")"
            }).ToList();
        }

        // =================================================================
        // GET: Admin/ImportAdmin (READ: Danh sách phiếu nhập)
        // =================================================================
        public ActionResult Index()
        {
            var receipts = db.ImportReceipt
                .Include(r => r.Supplier)
                .Include(r => r.Account)
                .OrderByDescending(r => r.importDate)
                .ToList();

            if (TempData["SuccessMessage"] != null)
                ViewBag.SuccessMessage = TempData["SuccessMessage"].ToString();

            if (TempData["ErrorMessage"] != null)
                ViewBag.ErrorMessage = TempData["ErrorMessage"].ToString();

            // Sửa lỗi: Trả về receipts (ImportReceipt Entity)
            return View(receipts);
        }

        // =================================================================
        // GET: Admin/ImportAdmin/Details/5 (READ: Xem chi tiết phiếu nhập)
        // =================================================================
        public ActionResult Details(int id)
        {
            var receipt = db.ImportReceipt
                .Include(r => r.Supplier)
                .Include(r => r.Account)
                .Include(r => r.ImportReceiptDetail)
                .Include("ImportReceiptDetail.Product")
                .FirstOrDefault(r => r.importId == id);

            if (receipt == null) return HttpNotFound();

            return View(receipt);
        }

        // =================================================================
        // GET: Admin/ImportAdmin/Create (CREATE - GET)
        // =================================================================
        public ActionResult Create()
        {
            LoadDropdowns();
            // Trả về ImportReceiptVM rỗng
            return View(new ImportReceiptVM() { Note = "" });
        }

        // =================================================================
        // POST: Admin/ImportAdmin/Create (CREATE - POST) -> SỬ DỤNG ImportReceiptVM
        // =================================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        [CultureFilter]
        public ActionResult Create(ImportReceiptVM model) // CHỈ SỬ DỤNG ImportReceiptVM
        {
            int currentStaffId = GetCurrentStaffId();

            // 1. Kiểm tra chi tiết có hợp lệ không
            var validDetails = model.Details?.Where(d => d.ProductId > 0 && d.Quantity > 0 && d.UnitCost >= 0).ToList();

            if (validDetails == null || !validDetails.Any())
            {
                ModelState.AddModelError("", "Vui lòng nhập ít nhất một sản phẩm với số lượng và giá vốn hợp lệ.");
            }

            if (ModelState.IsValid)
            {
                try
                {
                    // 2. CHUẨN BỊ DỮ LIỆU ĐỂ TRUYỀN VÀO SP
                    string importDetailsJson = JsonConvert.SerializeObject(validDetails);
                    decimal totalAmount = validDetails.Sum(d => d.Quantity * d.UnitCost);

                    // Cập nhật TotalAmount trong Model
                    model.TotalAmount = totalAmount;

                    // 3. GỌI STORED PROCEDURE
                    // LƯU Ý: Phải sử dụng thuộc tính PascalCase (SupplierId, Note) từ VM
                    var supplierIdParam = new SqlParameter("@supplierId", model.SupplierId);
                    var staffIdParam = new SqlParameter("@staffId", currentStaffId);
                    var noteParam = new SqlParameter("@note", (object)model.Note ?? DBNull.Value);
                    var detailsParam = new SqlParameter("@importDetails", importDetailsJson);
                    var totalAmountParam = new SqlParameter("@totalAmount", totalAmount);

                    // Thực thi SP và lấy ImportId mới
                    var newImportId = db.Database.SqlQuery<int>(
                        "EXEC sp_CreateNewImportReceipt @supplierId, @staffId, @note, @importDetails, @totalAmount",
                        supplierIdParam, staffIdParam, noteParam, detailsParam, totalAmountParam
                    ).FirstOrDefault();

                    // 4. CHUYỂN HƯỚNG VỀ TRANG DANH SÁCH
                    TempData["SuccessMessage"] = $"✅ Phiếu nhập kho #{newImportId} đã được tạo thành công và tồn kho đã cập nhật!";
                    return RedirectToAction("Index"); // CHẠY VỀ TRANG INDEX
                }
                catch (SqlException ex)
                {
                    ModelState.AddModelError("", "LỖI LƯU DỮ LIỆU (SQL Error): " + ex.Message);
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", "Lỗi hệ thống không xác định: " + ex.Message);
                }
            }

            // Nếu lỗi, tải lại View và giữ lại dữ liệu đã nhập
            // Sửa lỗi: Truyền SupplierId (PascalCase)
            LoadDropdowns(model.SupplierId);
            return View(model);
        }

        // =================================================================
        // GET: Admin/ImportAdmin/Edit/5 (UPDATE - GET)
        // =================================================================
        public ActionResult Edit(int id)
        {
            var receipt = db.ImportReceipt
                .Include(r => r.ImportReceiptDetail)
                .FirstOrDefault(r => r.importId == id);

            if (receipt == null) return HttpNotFound();

            LoadDropdowns(receipt.supplierId);
            // Trả về Entity Model
            return View(receipt);
        }

        // =================================================================
        // POST: Admin/ImportAdmin/Edit/5 (UPDATE - POST) - Dùng EF thuần cho thông tin chung
        // =================================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit(ImportReceipt model)
        {
            if (ModelState.IsValid)
            {
                var existingReceipt = db.ImportReceipt.Find(model.importId);
                if (existingReceipt == null) return HttpNotFound();

                existingReceipt.supplierId = model.supplierId;
                existingReceipt.note = model.note;
                db.Entry(existingReceipt).State = EntityState.Modified;

                try
                {
                    db.SaveChanges();
                    TempData["SuccessMessage"] = "✅ Cập nhật phiếu nhập thành công!";
                    return RedirectToAction("Index"); // CHẠY VỀ TRANG INDEX
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", "Lỗi lưu phiếu nhập: " + ex.Message);
                }
            }

            LoadDropdowns(model.supplierId);
            return View(model);
        }

        // =================================================================
        // POST: Admin/ImportAdmin/Delete/5 (DELETE: Xóa phiếu nhập)
        // =================================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Delete(int id)
        {
            try
            {
                // Dùng SP để đảm bảo hoàn tác tồn kho an toàn trong Transaction
                db.Database.ExecuteSqlCommand("EXEC sp_DeleteImportReceipt @importId", new SqlParameter("@importId", id));
            }
            catch (SqlException ex)
            {
                TempData["ErrorMessage"] = "LỖI: Xóa phiếu nhập thất bại. Vui lòng kiểm tra ràng buộc hoặc tồn kho: " + ex.Message;
                return RedirectToAction("Index");
            }
            catch (Exception)
            {
                TempData["ErrorMessage"] = "LỖI HỆ THỐNG khi xóa phiếu nhập.";
                return RedirectToAction("Index");
            }

            TempData["SuccessMessage"] = $"🗑️ Xóa phiếu nhập #{id} thành công và đã hoàn tác tồn kho!";
            return RedirectToAction("Index"); // CHẠY VỀ TRANG INDEX
        }

        // =================================================================
        // DISPOSE
        // =================================================================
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