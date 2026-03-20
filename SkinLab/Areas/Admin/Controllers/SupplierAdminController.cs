using SkinLab.Filters;
using SkinLab.Models;
using SkinLab.Models.DBContext;
using System;
using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;

namespace SkinLab.Areas.Admin.Controllers
{
    [AuthorizeAdmin]
    public class SupplierAdminController : Controller
    {
        private MyPhamStoreEntities db = new MyPhamStoreEntities();

        // GET: Admin/SupplierAdmin/Index
        public ActionResult Index()
        {
            var suppliers = db.Supplier.OrderBy(s => s.supplierName).ToList();
            return View(suppliers);
        }

        // GET: Admin/SupplierAdmin/Create
        public ActionResult Create()
        {
            return View(new Supplier());
        }

        // POST: Admin/SupplierAdmin/Create
        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Create(Supplier model)
        {
            if (ModelState.IsValid)
            {
                model.createdAt = DateTime.Now;
                db.Supplier.Add(model);
                db.SaveChanges();
                return RedirectToAction("Index");
            }
            return View(model);
        }

        // GET: Admin/SupplierAdmin/Edit/5
        public ActionResult Edit(int id)
        {
            var supplier = db.Supplier.Find(id);
            if (supplier == null) return HttpNotFound();
            return View(supplier);
        }

        // POST: Admin/SupplierAdmin/Edit/5
        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Edit(Supplier model)
        {
            if (ModelState.IsValid)
            {
                db.Entry(model).State = EntityState.Modified;
                db.SaveChanges();
                return RedirectToAction("Index");
            }
            return View(model);
        }

        // POST: Admin/SupplierAdmin/Delete/5
        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Delete(int id)
        {
            var supplier = db.Supplier.Find(id);
            if (supplier == null) return HttpNotFound();

            // LƯU Ý: Nếu nhà cung cấp này có phiếu nhập (ImportReceipt), bạn cần xử lý khóa ngoại!
            // Ví dụ: var hasReceipts = db.ImportReceipt.Any(r => r.supplierId == id);
            // Nếu có, bạn cần ngăn chặn việc xóa hoặc xóa luôn các phiếu nhập liên quan.

            db.Supplier.Remove(supplier);
            db.SaveChanges();
            return RedirectToAction("Index");
        }
    }
}