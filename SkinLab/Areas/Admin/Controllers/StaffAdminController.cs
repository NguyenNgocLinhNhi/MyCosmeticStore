using SkinLab.Filters;
using SkinLab.Models;
using SkinLab.Models.ViewModels;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;
using System.Web;
using SkinLab.Models.DBContext;

namespace SkinLab.Areas.Admin.Controllers
{
    [AuthorizeAdmin]
    public class StaffAdminController : Controller
    {
        private MyPhamStoreEntities db = new MyPhamStoreEntities();

        // ------------------ HÀM ÁNH XẠ ACCOUNT → ACCOUNTVM ------------------
        private AccountVM MapToStaffVM(Account account)
        {
            if (account == null) return null;

            var profile = account.UserProfile.FirstOrDefault();

            return new AccountVM
            {
                accountId = account.accountId,
                username = account.username,
                email = account.email,
                role = account.role,
                status = account.status,
                createdAt = account.createdAt,
                CustomerName = profile?.name,
                CustomerPhone = profile?.phone,
                CustomerAddress = profile?.address,
                CustomerBirthDate = profile?.birthDate
            };
        }

        // =================================================================
        // GET: Admin/StaffAdmin (READ: Danh sách nhân viên)
        // =================================================================
        public ActionResult Index()
        {
            var staffRoles = new[] { "Admin", "Staff", "Shipper" };

            var staffList = db.Account
                .Include(a => a.UserProfile)
                .Where(a => staffRoles.Contains(a.role))
                .OrderBy(a => a.role)
                .ThenBy(a => a.createdAt)
                .ToList()
                .Select(a => MapToStaffVM(a))
                .ToList();

            return View(staffList);
        }

        // =================================================================
        // GET: Admin/StaffAdmin/Create (CREATE: Thêm nhân viên mới)
        // =================================================================
        public ActionResult Create()
        {
            ViewBag.Roles = new SelectList(new[] { "Staff", "Shipper" });
            return View(new AccountVM());
        }

        // =================================================================
        // POST: Admin/StaffAdmin/Create (CREATE: Xử lý lưu nhân viên mới)
        // =================================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(AccountVM model)
        {
            // B1: Kiểm tra tính duy nhất TRƯỚC KHI LƯU
            bool usernameExists = db.Account.Any(a => a.username == model.username);
            bool emailExists = db.Account.Any(a => a.email == model.email);

            if (usernameExists)
            {
                ModelState.AddModelError("username", "Tên đăng nhập này đã tồn tại.");
            }
            if (emailExists)
            {
                ModelState.AddModelError("email", "Địa chỉ email này đã được sử dụng.");
            }

            // Nếu có lỗi, trả về View ngay
            if (!ModelState.IsValid)
            {
                ViewBag.Roles = new SelectList(new[] { "Staff", "Shipper" }, model.role);
                return View(model);
            }

            // B2: Tạo Account Entity
            var newAccount = new Account
            {
                username = model.username,
                password = "123", // Giả định mật khẩu mặc định/hash
                email = model.email,
                role = model.role,
                status = "Active",
                createdAt = DateTime.Now
            };
            db.Account.Add(newAccount);

            try
            {
                db.SaveChanges(); // LƯU Account (Nếu không có lỗi UNIQUE, sẽ thành công)
            }
            catch (System.Data.Entity.Infrastructure.DbUpdateException dbEx)
            {
                // Xử lý lỗi nếu kiểm tra UNIQUE KEY bị bỏ sót
                ModelState.AddModelError("", "Lỗi hệ thống: Tài khoản hoặc Email đã tồn tại. Vui lòng kiểm tra lại.");
                ViewBag.Roles = new SelectList(new[] { "Staff", "Shipper" }, model.role);
                return View(model);
            }

            // B3: Tạo UserProfile liên quan 
            var newProfile = new UserProfile
            {
                accountId = newAccount.accountId,
                name = model.CustomerName,
                phone = model.CustomerPhone,
                birthDate = model.CustomerBirthDate,
                address = model.CustomerAddress
            };
            db.UserProfile.Add(newProfile);
            db.SaveChanges();

            TempData["SuccessMessage"] = "✅ Thêm nhân viên thành công!";
            return RedirectToAction("Index");
        }

        // =================================================================
        // GET: Admin/StaffAdmin/Edit/5 (UPDATE: Sửa nhân viên)
        // =================================================================
        public ActionResult Edit(int id)
        {
            var accountEntity = db.Account
                .Include(a => a.UserProfile)
                .FirstOrDefault(a => a.accountId == id);

            if (accountEntity == null) return HttpNotFound();

            var model = MapToStaffVM(accountEntity);

            ViewBag.Roles = new SelectList(new[] { "Admin", "Staff", "Shipper" }, model.role);
            return View(model);
        }

        // =================================================================
        // POST: Admin/StaffAdmin/Edit/5 (UPDATE: Xử lý cập nhật)
        // =================================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit(AccountVM model)
        {
            // B1: Kiểm tra tính duy nhất khi chỉnh sửa (Loại trừ bản ghi hiện tại)
            bool usernameExists = db.Account.Any(a => a.username == model.username && a.accountId != model.accountId);
            bool emailExists = db.Account.Any(a => a.email == model.email && a.accountId != model.accountId);

            if (usernameExists)
            {
                ModelState.AddModelError("username", "Tên đăng nhập này đã tồn tại.");
            }
            if (emailExists)
            {
                ModelState.AddModelError("email", "Địa chỉ email này đã được sử dụng.");
            }

            if (ModelState.IsValid)
            {
                var accountEntity = db.Account.Find(model.accountId);
                var profileEntity = db.UserProfile.FirstOrDefault(p => p.accountId == model.accountId);

                if (accountEntity == null || profileEntity == null) return HttpNotFound();

                // Cập nhật Account
                accountEntity.email = model.email;
                accountEntity.role = model.role;
                accountEntity.status = model.status;

                // Cập nhật UserProfile
                profileEntity.name = model.CustomerName;
                profileEntity.phone = model.CustomerPhone;
                profileEntity.birthDate = model.CustomerBirthDate;
                profileEntity.address = model.CustomerAddress;

                db.SaveChanges();
                TempData["SuccessMessage"] = "✅ Cập nhật nhân viên thành công!";
                return RedirectToAction("Index");
            }

            ViewBag.Roles = new SelectList(new[] { "Admin", "Staff", "Shipper" }, model.role);
            return View(model);
        }

        // =================================================================
        // POST: Admin/StaffAdmin/Delete/5 (DELETE: Xử lý xóa nhân viên)
        // =================================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Delete(int id)
        {
            var account = db.Account.Find(id);
            if (account == null) return HttpNotFound();

            // Cần ngăn chặn việc Admin tự xóa chính mình nếu bạn có logic đó.
            if (account.role == "Admin")
            {
                TempData["ErrorMessage"] = "Không thể xóa tài khoản Quản trị viên này.";
                return RedirectToAction("Index");
            }

            // BƯỚC MỚI: XỬ LÝ KHÓA NGOẠI SUPPORT TICKET
            // Tìm tất cả các ticket đang được gán cho nhân viên này (staffId = id)
            var relatedTickets = db.SupportTicket.Where(t => t.staffId == id).ToList();

            if (relatedTickets.Any())
            {
                // Gán staffId về NULL để giải phóng ràng buộc khóa ngoại
                foreach (var ticket in relatedTickets)
                {
                    ticket.staffId = null;
                }
                db.SaveChanges(); // Lưu thay đổi trên bảng SupportTicket
            }

            // XÓA CÁC RÀNG BUỘC KHÁC (Nếu cần)
            // Tương tự, nếu nhân viên là managerId trong Warehouse, hoặc processedBy trong ReturnRequest, 
            // bạn cần set chúng về NULL nếu chúng là NULLABLE.

            // BƯỚC CUỐI: XÓA TÀI KHOẢN GỐC (ON DELETE CASCADE sẽ tự xóa UserProfile/ShipperProfile)
            db.Account.Remove(account);

            try
            {
                db.SaveChanges(); // Lệnh xóa SQL được thực thi
            }
            catch (System.Data.Entity.Infrastructure.DbUpdateException dbEx)
            {
                // Nếu lỗi xảy ra, thông báo và quay lại
                TempData["ErrorMessage"] = "Lỗi hệ thống: Không thể xóa nhân viên do ràng buộc dữ liệu.";
                return RedirectToAction("Index");
            }

            TempData["SuccessMessage"] = "🗑️ Xóa nhân viên thành công!";
            return RedirectToAction("Index");
        }
    }
}