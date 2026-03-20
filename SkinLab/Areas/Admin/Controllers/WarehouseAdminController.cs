using SkinLab.Filters;
using SkinLab.Models;
using System.Linq;
using System.Web.Mvc;
using System.Data.Entity;
using System;
using SkinLab.Models.DBContext;

namespace SkinLab.Areas.Admin.Controllers
{
    [AuthorizeAdmin]
    public class WarehouseAdminController : Controller
    {
        private MyPhamStoreEntities db = new MyPhamStoreEntities();

        // GET: Admin/WarehouseAdmin/Index
        public ActionResult Index()
        {
            var warehouses = db.Warehouse
                               .Include(w => w.Account.UserProfile) // Giả định managerId liên kết đến Account
                               .OrderBy(w => w.warehouseName)
                               .ToList();
            return View(warehouses);
        }

        // GET: Admin/WarehouseAdmin/Create
        public ActionResult Create()
        {
            // Lấy danh sách nhân viên để gán làm quản lý
            ViewBag.Managers = new SelectList(db.Account.Where(a => a.role == "Staff" || a.role == "Admin"), "accountId", "username");
            return View(new Warehouse());
        }

        // POST: Admin/WarehouseAdmin/Create
        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Create(Warehouse model)
        {
            if (ModelState.IsValid)
            {
                db.Warehouse.Add(model);
                db.SaveChanges();
                return RedirectToAction("Index");
            }
            ViewBag.Managers = new SelectList(db.Account.Where(a => a.role == "Staff" || a.role == "Admin"), "accountId", "username", model.managerId);
            return View(model);
        }

        // GET: Admin/WarehouseAdmin/Edit/5
        public ActionResult Edit(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(System.Net.HttpStatusCode.BadRequest);
            }
            Warehouse warehouse = db.Warehouse.Find(id);
            if (warehouse == null)
            {
                return HttpNotFound();
            }
            // Lấy danh sách nhân viên để gán làm quản lý
            ViewBag.Managers = new SelectList(db.Account.Where(a => a.role == "Staff" || a.role == "Admin"), "accountId", "username", warehouse.managerId);
            return View(warehouse);
        }

        // POST: Admin/WarehouseAdmin/Edit/5
        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Edit([Bind(Include = "warehouseId,warehouseName,address,managerId")] Warehouse warehouse)
        {
            if (ModelState.IsValid)
            {
                db.Entry(warehouse).State = EntityState.Modified;
                db.SaveChanges();
                return RedirectToAction("Index");
            }
            ViewBag.Managers = new SelectList(db.Account.Where(a => a.role == "Staff" || a.role == "Admin"), "accountId", "username", warehouse.managerId);
            return View(warehouse);
        }

        // GET: Admin/WarehouseAdmin/Delete/5
        public ActionResult Delete(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(System.Net.HttpStatusCode.BadRequest);
            }
            Warehouse warehouse = db.Warehouse
                                    .Include(w => w.Account.UserProfile)
                                    .SingleOrDefault(w => w.warehouseId == id);
            if (warehouse == null)
            {
                return HttpNotFound();
            }
            return View(warehouse);
        }

        // POST: Admin/WarehouseAdmin/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteConfirmed(int id)
        {
            Warehouse warehouse = db.Warehouse.Find(id);
            if (warehouse == null)
            {
                // Xử lý trường hợp không tìm thấy (mặc dù đã kiểm tra ở GET)
                return HttpNotFound();
            }

            // Kiểm tra ràng buộc (nếu cần) trước khi xóa
            // Ví dụ: Kiểm tra xem kho có còn sản phẩm nào không

            db.Warehouse.Remove(warehouse);
            db.SaveChanges();
            return RedirectToAction("Index");
        }

        // GET: Admin/WarehouseAdmin/Details/5
        public ActionResult Details(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(System.Net.HttpStatusCode.BadRequest);
            }
            // Bao gồm Account và UserProfile để hiển thị thông tin người quản lý
            Warehouse warehouse = db.Warehouse
                                    .Include(w => w.Account.UserProfile)
                                    .SingleOrDefault(w => w.warehouseId == id);
            if (warehouse == null)
            {
                return HttpNotFound();
            }
            return View(warehouse);
        }
    }
}