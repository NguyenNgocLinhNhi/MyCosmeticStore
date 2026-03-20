using SkinLab.Models.DBContext;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;

namespace SkinLab.Controllers
{
    public class OrderController : Controller
    {
        private MyPhamStoreEntities db = new MyPhamStoreEntities();

        // GET: Order/OrderConfirmation/5
        // Hiển thị chi tiết đơn hàng đã đặt thành công
        public ActionResult OrderConfirmation(int id)
        {
            ViewBag.Title = "Xác Nhận Đơn Hàng";

            // Lấy Order và chi tiết Order từ DB
            var order = db.Order
                          .Include("OrderDetails.Product") // Tải chi tiết và sản phẩm
                          .FirstOrDefault(o => o.orderId == id);

            if (order == null)
            {
                return HttpNotFound();
            }

            return View(order);
        }

        // Action PlaceOrder (NẾU CẦN: Xử lý lại logic POST từ CartController)
        // Hiện tại, logic PlaceOrder đã nằm trong CartController, nên không cần Action POST ở đây.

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