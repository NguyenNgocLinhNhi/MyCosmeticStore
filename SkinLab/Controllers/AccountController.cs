using SkinLab.Models.ViewModels;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Data.Entity.Validation;
using System.IO;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using System.Web.Security;
using SkinLab.Models.DBContext;

namespace SkinLab.Controllers
{
    public class AccountController : Controller
    {
        private MyPhamStoreEntities db = new MyPhamStoreEntities();

        // GET: Account/Login
        public ActionResult Login()
        {
            var user = Session["User"] as Account;

            // Kiểm tra và chuyển hướng dựa trên vai trò
            if (user != null)
            {
                if (user.role != null && (user.role.ToLower() == "admin" || user.role.ToLower() == "staff"))
                    return RedirectToAction("Index", "Dashboard", new { area = "Admin" });
                else
                    return RedirectToAction("Index", "Home", new { area = "" });
            }
            return View();
        }

        // POST: Account/Login (Sử dụng Username HOẶC Email)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Login(LoginViewModel model, string returnUrl)
        {
            if (ModelState.IsValid)
            {
                var user = db.Account.SingleOrDefault(a =>
                    (a.username == model.LoginIdentifier || a.email == model.LoginIdentifier) &&
                    a.password == model.Password &&
                    a.status == "Active"
                );

                if (user != null)
                {
                    FormsAuthentication.SetAuthCookie(user.username, model.RememberMe);
                    Session["User"] = user;

                    if (user.role != null && (user.role.ToLower() == "admin" || user.role.ToLower() == "staff"))
                    {
                        return RedirectToAction("Index", "Dashboard", new { area = "Admin" });
                    }

                    if (Url.IsLocalUrl(returnUrl)) return Redirect(returnUrl);
                    return RedirectToAction("Index", "Home");
                }

                ModelState.AddModelError("", "Tên đăng nhập/Email hoặc mật khẩu không đúng.");
            }
            return View(model);
        }

        // GET: Account/Register
        public ActionResult Register()
        {
            return View();
        }

        // POST: Account/Register (Xử lý form đăng ký)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Register(RegisterViewModel model)
        {
            if (ModelState.IsValid)
            {
                // 1. Tạo đối tượng Account (logic giữ nguyên)
                var newAccount = new Account
                {
                    username = model.Username,
                    password = model.Password,
                    email = model.Email,
                    role = "Customer",
                    status = "Active",
                    createdAt = DateTime.Now
                };

                // 2. Tạo đối tượng UserProfile thủ công (logic giữ nguyên)
                var newProfile = new UserProfile
                {
                    name = string.IsNullOrEmpty(model.FullName) ? newAccount.username : model.FullName,
                    phone = model.PhoneNumber,
                    address = "Chưa cập nhật",
                    // ... (các thuộc tính profile khác)
                };

                try
                {
                    db.Account.Add(newAccount);
                    db.SaveChanges();

                    // Lấy accountId để tạo các mục phụ thuộc
                    int newAccountId = newAccount.accountId;

                    // 3. Tạo Giỏ hàng (Cart) và Wishlist
                    db.Cart.Add(new Cart { accountId = newAccountId, createdAt = DateTime.Now });
                    db.Wishlist.Add(new Wishlist { accountId = newAccountId, createdAt = DateTime.Now });
                    db.SaveChanges();

                    // 🔥 THAY ĐỔI QUAN TRỌNG: KHÔNG tự động đăng nhập. Chuyển về trang Login.
                    TempData["Success"] = "Đăng ký thành công! Vui lòng Đăng nhập để bắt đầu mua sắm.";

                    // Chạy về trang Đăng nhập
                    return RedirectToAction("Login");
                }
                catch (DbEntityValidationException ex)
                {
                    ModelState.AddModelError("", "Lỗi trong quá trình lưu dữ liệu.");
                    return View(model);
                }
            }
            return View(model);
        }

        // POST: Account/LogOut
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult LogOut()
        {
            FormsAuthentication.SignOut();
            Session.Abandon();
            return RedirectToAction("Index", "Home");
        }

        // AJAX POST: Kiểm tra Username
        [HttpPost]
        public JsonResult CheckUsernameAvailability(string username)
        {
            var isAvailable = !db.Account.Any(a => a.username == username);
            return Json(isAvailable, JsonRequestBehavior.AllowGet);
        }

        // AJAX POST: Kiểm tra Email
        [HttpPost]
        public JsonResult CheckEmailAvailability(string email)
        {
            var isAvailable = !db.Account.Any(a => a.email == email);
            return Json(isAvailable, JsonRequestBehavior.AllowGet);
        }

        // GET: Account/Profile
        [Authorize(Roles = "Customer,Admin,Staff,Shipper")]
        public ActionResult Profile()
        {
            var username = User.Identity.Name;
            var account = db.Account.SingleOrDefault(a => a.username == username);

            if (account == null) return HttpNotFound();

            // Sửa lỗi: Đảm bảo UserProfile được tải an toàn 
            var profile = db.UserProfile.SingleOrDefault(p => p.accountId == account.accountId);

            if (profile == null) return HttpNotFound("Profile not found");

            var model = new UserProfileViewModel
            {
                Name = profile.name,
                Phone = profile.phone,
                Address = profile.address,
                BirthDate = profile.birthDate,
                Email = account.email,
                CurrentAvatarUrl = profile.AvatarUrl
            };

            return View(model);
        }

        // POST: Account/Profile (Xử lý chỉnh sửa thông tin)
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Customer,Admin,Staff,Shipper")]
        public ActionResult Profile(UserProfileViewModel model)
        {
            var username = User.Identity.Name;

            var account = db.Account.SingleOrDefault(a => a.username == username);
            if (account == null) return HttpNotFound("Account not found.");

            var profile = db.UserProfile.SingleOrDefault(p => p.accountId == account.accountId);
            if (profile == null) return HttpNotFound("Profile not found.");

            if (ModelState.IsValid)
            {
                // 1. Cập nhật UserProfile
                profile.name = model.Name;
                profile.phone = model.Phone;
                profile.address = model.Address;
                profile.birthDate = model.BirthDate;

                // 2. Cập nhật Account (Email)
                if (account.email != model.Email && db.Account.Any(a => a.email == model.Email))
                {
                    ModelState.AddModelError("Email", "Email này đã được sử dụng bởi tài khoản khác.");
                    model.CurrentAvatarUrl = profile.AvatarUrl;
                    return View(model);
                }
                account.email = model.Email;

                // 3. Đổi mật khẩu
                if (!string.IsNullOrEmpty(model.NewPassword))
                {
                    if (model.NewPassword.Length < 6)
                    {
                        ModelState.AddModelError("NewPassword", "Mật khẩu mới phải dài ít nhất 6 ký tự.");
                        model.CurrentAvatarUrl = profile.AvatarUrl;
                        return View(model);
                    }
                    account.password = model.NewPassword;
                }

                // 4. XỬ LÝ LƯU AVATAR 
                if (model.AvatarFile != null && model.AvatarFile.ContentLength > 0)
                {
                    string fileName = account.accountId + "_" + Path.GetFileName(model.AvatarFile.FileName);
                    string folderPath = Server.MapPath("~/Content/Uploads/Avatars/");

                    if (!Directory.Exists(folderPath))
                    {
                        Directory.CreateDirectory(folderPath);
                    }

                    string filePath = Path.Combine(folderPath, fileName);
                    model.AvatarFile.SaveAs(filePath);
                    profile.AvatarUrl = "/Content/Uploads/Avatars/" + fileName;
                }


                db.SaveChanges();
                TempData["Success"] = "Cập nhật hồ sơ thành công!";
                return RedirectToAction("Profile");
            }

            model.CurrentAvatarUrl = profile.AvatarUrl;

            return View(model);
        }

        // GET: Account/OrderDetails/5
        [Authorize(Roles = "Customer")]
        public ActionResult OrderDetails(int id)
        {
            string username = User.Identity.Name;
            var account = db.Account.SingleOrDefault(a => a.username == username);

            // Xử lý an toàn nếu account == null (dù đã có Authorize)
            if (account == null) return RedirectToAction("Login");


            // 1. Tải đơn hàng chi tiết (chỉ cho phép Customer xem đơn hàng của chính họ)
            var order = db.Order
                             .Include(o => o.Account)
                             .Include(o => o.Account.UserProfile)
                             .Include(o => o.OrderDetail.Select(od => od.Product))
                             .Include(o => o.OrderDetail.Select(od => od.Product.Brand))
                             .Include(o => o.ShipperProfile)
                             .SingleOrDefault(o => o.orderId == id && o.accountId == account.accountId);

            if (order == null)
            {
                return HttpNotFound("Không tìm thấy đơn hàng hoặc bạn không có quyền xem.");
            }

            var userProfile = order.Account.UserProfile.FirstOrDefault();

            // 2. Map sang OrderDetailsViewModel
            var viewModel = new OrderDetailsViewModel
            {
                OrderId = order.orderId,
                OrderDate = order.orderDate.HasValue ? order.orderDate.Value : DateTime.Now,
                Status = order.status,
                PaymentStatus = order.paymentStatus,
                TotalAmount = order.totalAmount ?? 0,
                ShippingFee = order.shippingFee ?? 0,

                // Thông tin Khách hàng
                CustomerName = userProfile?.name ?? "N/A",
                ShippingAddress = order.shippingAddress,
                CustomerPhone = userProfile?.phone,

                // Thông tin Shipper
                ShipperName = order.ShipperProfile?.name,
                ShipperPhone = order.ShipperProfile?.phone,

                // Chi tiết sản phẩm
                Items = order.OrderDetail.Select(od => new OrderDetailItem
                {
                    ProductName = od.Product.name,
                    BrandName = od.Product.Brand.brandName,
                    Quantity = od.quantity,
                    UnitPrice = od.unitPrice,
                    ImageUrl = od.Product.imageUrl
                }).ToList()
            };

            ViewBag.Title = $"Chi tiết Đơn hàng #{id}";
            return View(viewModel);
        }

        // POST: Account/CancelOrder
        [HttpPost]
        [Authorize(Roles = "Customer")]
        public ActionResult CancelOrder(int orderId)
        {
            string username = User.Identity.Name;
            var account = db.Account.SingleOrDefault(a => a.username == username);

            if (account == null) return Json(new { success = false, message = "Lỗi xác thực." });

            // 1. Tải đơn hàng (chỉ hủy đơn hàng của mình và đang ở trạng thái Pending)
            var order = db.Order
                             .SingleOrDefault(o =>
                                 o.orderId == orderId &&
                                 o.accountId == account.accountId &&
                                 o.status == "Pending"); // CHỈ CHO PHÉP HỦY KHI ĐANG PENDING

            if (order == null)
            {
                return Json(new { success = false, message = "Không tìm thấy đơn hàng hoặc đơn hàng không thể hủy." });
            }

            try
            {
                // 2. Cập nhật trạng thái
                order.status = "Cancelled";

                db.SaveChanges();

                return Json(new { success = true, message = $"Đơn hàng #{orderId} đã được hủy thành công!" });
            }
            catch (Exception)
            {
                return Json(new { success = false, message = "Lỗi hệ thống khi hủy đơn. Vui lòng thử lại sau." });
            }
        }

        // GET: Account/OrderHistory
        [Authorize(Roles = "Customer")]
        public ActionResult OrderHistory()
        {
            string username = User.Identity.Name;
            var account = db.Account.SingleOrDefault(a => a.username == username);

            if (account == null) return RedirectToAction("Login");

            // Tải tất cả các đơn hàng của người dùng này, sắp xếp theo ngày gần nhất
            var orders = db.Order
                             .Include(o => o.OrderDetail) // Cần để đếm số lượng sản phẩm
                             .Where(o => o.accountId == account.accountId)
                             .OrderByDescending(o => o.orderDate)
                             .ToList();

            // Map sang OrderHistoryViewModel
            var viewModel = orders.Select(o => new OrderHistoryViewModel
            {
                OrderId = o.orderId,
                OrderDate = o.orderDate ?? DateTime.MinValue,
                Status = o.status,
                TotalAmount = o.totalAmount ?? 0,
                TotalItems = o.OrderDetail.Sum(od => od.quantity),
                PaymentStatus = o.paymentStatus
            }).ToList();

            ViewBag.Title = "Lịch sử Đơn hàng";
            return View(viewModel);
        }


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