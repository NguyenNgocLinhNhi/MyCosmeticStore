using OfficeOpenXml;
using OfficeOpenXml.Style;
using SkinLab.Filters;
using SkinLab.Models;
using SkinLab.Models.DBContext;
using SkinLab.Models.ViewModels;
using System;
using System.Data.Entity;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Web;
using System.Web.Mvc;

namespace SkinLab.Areas.Admin.Controllers
{
    [AuthorizeAdmin]
    public class ProductAdminController : Controller
    {
        private MyPhamStoreEntities db = new MyPhamStoreEntities();

        // ======================================================
        // 🧩 HÀM ÁNH XẠ ENTITY → VIEWMODEL
        // ======================================================
        private ProductVM MapToProductVM(Product p)
        {
            return new ProductVM
            {
                ProductId = p.productId,
                Name = p.name,
                Description = p.description,
                Price = p.price,
                Stock = p.stock,
                ImageUrl = p.imageUrl,
                Status = p.status,
                CategoryId = p.categoryId,
                BrandId = p.brandId,
                CategoryName = p.Category?.name,
                BrandName = p.Brand?.brandName
            };
        }

        // ======================================================
        // 📋 DANH SÁCH SẢN PHẨM (READ)
        // ======================================================
        public ActionResult Index()
        {
            var products = db.Product
                .Include(p => p.Category)
                .Include(p => p.Brand)
                .OrderByDescending(p => p.updatedAt)
                .ToList()
                .Select(MapToProductVM)
                .ToList();

            // ✅ Hiển thị thông báo (sau redirect)
            if (TempData["SuccessMessage"] != null)
                ViewBag.SuccessMessage = TempData["SuccessMessage"].ToString();

            return View(products);
        }

        // ======================================================
        // 🆕 TẠO SẢN PHẨM (CREATE)
        // ======================================================
        public ActionResult Create()
        {
            LoadDropdowns();
            return View();
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Create(ProductVM model, HttpPostedFileBase newImageFile)
        {
            LoadDropdowns(model.CategoryId, model.BrandId);

            if (!ModelState.IsValid)
                return View(model);

            var product = new Product
            {
                name = model.Name,
                description = model.Description,
                price = model.Price ?? 0,
                stock = model.Stock ?? 0,
                status = model.Status ?? "Available",
                categoryId = model.CategoryId,
                brandId = model.BrandId,
                costPrice = 0,
                createdAt = DateTime.Now,
                updatedAt = DateTime.Now
            };

            db.Product.Add(product);
            db.SaveChanges();

            // ✅ Lưu ảnh nếu có
            if (newImageFile != null && newImageFile.ContentLength > 0)
            {
                product.imageUrl = SaveImage(newImageFile, product.productId);
                db.SaveChanges();
            }

            TempData["SuccessMessage"] = "✅ Thêm sản phẩm mới thành công!";
            return RedirectToAction("Index");
        }

        // =================================================================
        // GET: Admin/ProductAdmin/Edit/5 (TRẢ VỀ FORM ĐIỀN SẴN)
        // =================================================================
        public ActionResult Edit(int id)
        {
            var productEntity = db.Product
                                 .Include(p => p.Category)
                                 .Include(p => p.Brand)
                                 .FirstOrDefault(p => p.productId == id);

            if (productEntity == null) return HttpNotFound();

            var model = MapToProductVM(productEntity);

            // Tải DropDownList với giá trị đã chọn
            LoadDropdowns(model.CategoryId, model.BrandId);

            return View(model);
        }

        // =================================================================
        // POST: Admin/ProductAdmin/Edit/5 (LƯU DỮ LIỆU)
        // =================================================================
        [HttpPost, ValidateAntiForgeryToken]
        // Nhận tham số newImageFile (tên trong View)
        public ActionResult Edit(ProductVM model, HttpPostedFileBase newImageFile)
        {
            // Tải lại DropDownList
            LoadDropdowns(model.CategoryId, model.BrandId);

            // Tái tạo validation cho các trường cần thiết trong trường hợp View không dùng Validation Helper
            if (model.Price <= 0) ModelState.AddModelError("Price", "Giá bán phải lớn hơn 0.");
            if (model.Stock < 0) ModelState.AddModelError("Stock", "Số lượng tồn không hợp lệ.");
            if (model.CategoryId == null) ModelState.AddModelError("CategoryId", "Vui lòng chọn Danh mục.");
            if (model.BrandId == null) ModelState.AddModelError("BrandId", "Vui lòng chọn Thương hiệu.");


            if (ModelState.IsValid)
            {
                var product = db.Product.Find(model.ProductId);
                if (product == null) return HttpNotFound();

                // 2. Cập nhật các trường dữ liệu
                product.name = model.Name;
                product.description = model.Description;
                product.price = model.Price.Value;
                product.status = model.Status;
                product.categoryId = model.CategoryId;
                product.brandId = model.BrandId;
                product.stock = model.Stock.Value;
                product.updatedAt = DateTime.Now;

                // 3. Xử lý Upload File
                if (newImageFile != null && newImageFile.ContentLength > 0)
                {
                    try
                    {
                        string extension = Path.GetExtension(newImageFile.FileName);
                        string fileName = product.productId + "_" + Guid.NewGuid().ToString("N") + extension;

                        string path = Path.Combine(Server.MapPath("~/Uploads/Products"), fileName);
                        if (!Directory.Exists(Server.MapPath("~/Uploads/Products")))
                        {
                            Directory.CreateDirectory(Server.MapPath("~/Uploads/Products"));
                        }

                        newImageFile.SaveAs(path);
                        product.imageUrl = "/Uploads/Products/" + fileName;
                    }
                    catch (Exception ex)
                    {
                        ModelState.AddModelError("newImageFile", "Lỗi khi tải ảnh lên: " + ex.Message);
                        return View(model);
                    }
                }
                else
                {
                    // Giữ lại URL cũ/sửa từ trường ẩn (View không có trường ẩn, nhưng chúng ta dùng ImageUrl trong model)
                    product.imageUrl = model.ImageUrl;
                }

                // 4. Thực hiện lưu với cơ chế bắt lỗi chi tiết
                try
                {
                    db.SaveChanges();
                }
                catch (System.Data.Entity.Validation.DbEntityValidationException ex)
                {
                    // Mã HIỂN THỊ LỖI CHI TIẾT
                    var errors = ex.EntityValidationErrors.SelectMany(x => x.ValidationErrors).Select(x => x.PropertyName + ": " + x.ErrorMessage);
                    var fullError = string.Join("; ", errors);
                    ModelState.AddModelError("", "LỖI CẬP NHẬT DỮ LIỆU: Vui lòng kiểm tra lại. " + fullError);
                    return View(model);
                }

                TempData["SuccessMessage"] = "✅ Cập nhật sản phẩm thành công!";
                return RedirectToAction("Index");
            }

            return View(model);
        }

        // ======================================================
        // 🗑️ XOÁ SẢN PHẨM (ĐÃ THÊM XÓA COSTOFGOODSSOLDLOG)
        // ======================================================
        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Delete(int id)
        {
            var product = db.Product.Find(id);
            if (product == null)
                return HttpNotFound();

            // 1. Tìm tất cả OrderDetail liên quan đến sản phẩm này
            var orderDetails = db.OrderDetail.Where(od => od.productId == id).ToList();

            // 2. 🔥 KHẮC PHỤC LỖI: Xóa CostOfGoodsSoldLog (phụ thuộc vào OrderDetail) trước
            foreach (var od in orderDetails)
            {
                // Tìm và xóa các bản ghi Log tham chiếu đến OrderDetail này
                var logs = db.CostOfGoodsSoldLog.Where(l => l.orderDetailId == od.orderDetailId).ToList();
                if (logs.Any())
                {
                    db.CostOfGoodsSoldLog.RemoveRange(logs);
                }
            }

            // 3. Xoá ràng buộc còn lại
            // Xóa OrderDetail (Chỉ có thể xóa sau khi CostOfGoodsSoldLog đã được dọn dẹp)
            db.OrderDetail.RemoveRange(orderDetails);

            // Xóa các bảng phụ thuộc khác (Giữ nguyên)
            db.Review.RemoveRange(db.Review.Where(r => r.productId == id));
            db.UserBehavior.RemoveRange(db.UserBehavior.Where(ub => ub.productId == id));
            db.WishlistItem.RemoveRange(db.WishlistItem.Where(wi => wi.productId == id));

            // Xóa ProductRanking
            var ranking = db.ProductRanking.Find(id);
            if (ranking != null)
                db.ProductRanking.Remove(ranking);

            // 4. Xóa sản phẩm chính và lưu thay đổi
            db.Product.Remove(product);
            db.SaveChanges();

            TempData["SuccessMessage"] = "🗑️ Xóa sản phẩm thành công!";
            return RedirectToAction("Index");
        }

        // ======================================================
        // 📊 HÀNH ĐỘNG KHÁC
        // ======================================================
        [HttpGet] // <-- KHUYẾN NGHỊ: Thêm [HttpGet] để định tuyến chính xác
        public ActionResult ExportCSV()
        {
            var products = db.Product.Include("Category").Include("Brand").ToList();

            // Tạo nội dung CSV
            var sb = new StringBuilder();
            sb.AppendLine("ID,Tên sản phẩm,Giá,Thương hiệu,Danh mục,Số lượng tồn");

            foreach (var p in products)
            {
                // Xử lý dữ liệu chứa dấu phẩy bằng cách bao trong dấu ngoặc kép
                sb.AppendLine($"{p.productId},\"{p.name}\",{p.costPrice},\"{p.Brand?.brandName}\",\"{p.Category?.categoryId}");
            }

            // Chuyển nội dung sang mảng byte UTF-8
            var csvBytes = Encoding.UTF8.GetBytes(sb.ToString());

            // Trả file về trình duyệt
            return File(csvBytes, "text/csv", "DanhSachSanPham.csv");
        }

        // ======================================================
        // 🔧 HÀM PHỤ
        // ======================================================
        private string SaveImage(HttpPostedFileBase file, int productId)
        {
            string uploadDir = Server.MapPath("~/Uploads/Products");
            if (!Directory.Exists(uploadDir))
                Directory.CreateDirectory(uploadDir);

            string fileName = $"{productId}_{Guid.NewGuid():N}{Path.GetExtension(file.FileName)}";
            string filePath = Path.Combine(uploadDir, fileName);
            file.SaveAs(filePath);

            return "/Uploads/Products/" + fileName;
        }

        private void LoadDropdowns(int? categoryId = null, int? brandId = null)
        {
            ViewBag.categoryId = new SelectList(db.Category, "categoryId", "name", categoryId);
            ViewBag.brandId = new SelectList(db.Brand, "brandId", "brandName", brandId);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                db.Dispose();
            base.Dispose(disposing);
        }
    }
}