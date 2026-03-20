using SkinLab.Filters; // Hoặc sử dụng System.Web.Mvc.Authorize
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
    // Chỉ cho phép tài khoản có vai trò Shipper truy cập
    [Authorize(Roles = "Shipper,Admin")]
    public class ShipperController : Controller
    {
        private MyPhamStoreEntities db = new MyPhamStoreEntities();

        // Hàm lấy ID Shipper đang đăng nhập
        private int GetCurrentShipperId()
        {
            // Lấy username của người dùng đang đăng nhập
            string currentUsername = User.Identity.Name;

            // Tìm accountId
            var account = db.Account.FirstOrDefault(a => a.username == currentUsername);
            if (account == null) return 0;

            // Tìm shipperId tương ứng từ bảng ShipperProfile
            var shipperProfile = db.ShipperProfile.FirstOrDefault(s => s.accountId == account.accountId);

            return shipperProfile?.shipperId ?? 0;
        }

        // =================================================================
        // GET: Admin/Shipper (Dashboard/Danh sách đơn hàng của Shipper)
        // =================================================================
        public ActionResult Index()
        {
            int shipperId = GetCurrentShipperId();
            if (shipperId == 0)
            {
                // Nếu không tìm thấy ShipperProfile, từ chối truy cập hoặc chuyển hướng
                return RedirectToAction("Login", "Account");
            }

            // Lấy các lô hàng (Shipment) được gán cho Shipper này
            var shipments = db.Shipment
                .Include(s => s.Order)
                .Include(s => s.Order.Account.UserProfile)
                .Include(s => s.ShippingCompany)
                .Where(s => s.shipperId == shipperId)
                .OrderBy(s => s.shipDate)
                .ToList();

            // Nếu bạn muốn dùng VM riêng cho Shipper, bạn cần tạo nó.
            return View(shipments);
        }

        // =================================================================
        // GET: Admin/Shipper/UpdateStatus/1 (Form cập nhật trạng thái lô hàng)
        // =================================================================
        public ActionResult UpdateStatus(int id)
        {
            int shipperId = GetCurrentShipperId();

            // Chỉ cho phép Shipper sửa lô hàng của chính mình
            var shipment = db.Shipment
                .Include(s => s.Order)
                .FirstOrDefault(s => s.shipmentId == id && s.shipperId == shipperId);

            if (shipment == null)
            {
                return HttpNotFound();
            }

            // Danh sách trạng thái mà shipper có thể cập nhật
            ViewBag.StatusList = new SelectList(new[] { "Đang giao", "Đã giao", "Giao thất bại" }, shipment.status);

            return View(shipment);
        }

        // =================================================================
        // POST: Admin/Shipper/UpdateStatus/1 (Xử lý cập nhật trạng thái)
        // =================================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult UpdateStatus(Shipment model)
        {
            int shipperId = GetCurrentShipperId();

            if (ModelState.IsValid)
            {
                var existingShipment = db.Shipment.Find(model.shipmentId);

                // Kiểm tra lại ShipperID
                if (existingShipment == null || existingShipment.shipperId != shipperId)
                {
                    return new HttpStatusCodeResult(System.Net.HttpStatusCode.Forbidden);
                }

                // Cập nhật trạng thái lô hàng (Trigger SQL sẽ ghi log vào ShippingHistory)
                existingShipment.status = model.status;
                existingShipment.actualDeliveryDate = (model.status == "Đã giao") ? DateTime.Now : existingShipment.actualDeliveryDate;

                db.SaveChanges();

                // Cập nhật trạng thái đơn hàng (Order) theo lô hàng
                var order = db.Order.Find(existingShipment.orderId);
                if (order != null)
                {
                    order.status = (model.status == "Đã giao") ? "Delivered" : model.status; // Ánh xạ trạng thái
                    db.SaveChanges();
                }

                return RedirectToAction("Index");
            }

            ViewBag.StatusList = new SelectList(new[] { "Đang giao", "Đã giao", "Giao thất bại" }, model.status);
            return View(model);
        }
    }
}