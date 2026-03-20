using SkinLab.Models.DBContext;
using SkinLab.Models.ViewModels;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Data.Entity.Infrastructure;
using System.Linq;
using System.Web.Mvc;
using System.Web.Security;

namespace SkinLab.Controllers
{
    public class CartController : Controller
    {
        private MyPhamStoreEntities db = new MyPhamStoreEntities();

        private string CleanProductName(string originalName)
        {
            if (string.IsNullOrEmpty(originalName)) return "";
            int index = originalName.IndexOf(" - ");
            if (index > 0)
            {
                return originalName.Substring(index + 3).Trim();
            }
            return originalName;
        }

        // =================================================================
        // GET: Cart/Index (Trang Giỏ hàng)
        // =================================================================
        [AllowAnonymous] // Cho phép khách hàng chưa đăng nhập xem
        public ActionResult Index()
        {
            string username = User.Identity.IsAuthenticated ? User.Identity.Name : null;
            int? currentAccountId = null;
            Cart cart = null;

            if (!string.IsNullOrEmpty(username))
            {
                var account = db.Account.SingleOrDefault(a => a.username == username);
                if (account != null)
                {
                    currentAccountId = account.accountId;
                    // Truy vấn giỏ hàng an toàn
                    cart = db.Cart
                        .Include(c => c.CartItem.Select(ci => ci.Product.Brand))
                        .SingleOrDefault(c => c.accountId == currentAccountId);
                }
            }

            // Xử lý Giỏ hàng trống hoặc Người dùng chưa đăng nhập
            if (cart == null || !cart.CartItem.Any())
            {
                // Logic lấy sản phẩm ngẫu nhiên cho khách hàng (Nếu giỏ trống)
                ViewBag.RecommendedProducts = db.Product
                    .Include(p => p.Brand)
                    .Where(p => p.status == "Available")
                    .OrderBy(p => Guid.NewGuid())
                    .Take(4)
                    .ToList();

                return View(new List<CartItemViewModel>());
            }

            // Map Entity sang ViewModel
            var viewModel = cart.CartItem.Select(ci => new CartItemViewModel
            {
                CartItemId = ci.cartItemId,
                ProductId = ci.productId,
                ProductName = CleanProductName(ci.Product.name),
                BrandName = ci.Product.Brand.brandName,
                ImageUrl = ci.Product.imageUrl,
                Price = ci.Product.price,
                Quantity = ci.quantity,
                TotalPrice = ci.quantity * ci.Product.price,
                StockAvailable = ci.Product.stock
            }).ToList();

            ViewBag.Subtotal = viewModel.Sum(vm => vm.TotalPrice);

            return View(viewModel);
        }

        // =================================================================
        // AJAX POST: Thêm sản phẩm vào giỏ hàng
        // =================================================================
        [HttpPost]
        [AllowAnonymous] // 🔥 Cho phép Anonymous truy cập để kiểm tra và trả về thông báo
        public JsonResult AddItem(int productId, int quantity = 1)
        {
            // 1. KIỂM TRA ĐĂNG NHẬP (LOGIC MỚI)
            if (!User.Identity.IsAuthenticated)
            {
                // Trả về cờ requiresLogin = true để JS xử lý và chuyển hướng đến Đăng ký
                return Json(new { success = false, requiresLogin = true, message = "Bạn cần Đăng nhập/Đăng ký để thêm sản phẩm vào giỏ hàng." });
            }

            // 2. LOGIC THÊM SẢN PHẨM (Chỉ chạy khi đã xác thực)
            if (quantity <= 0) return Json(new { success = false, message = "Số lượng phải lớn hơn 0." });

            string username = User.Identity.Name;
            var account = db.Account.SingleOrDefault(a => a.username == username);
            if (account == null) return Json(new { success = false, message = "Lỗi xác thực. Vui lòng đăng nhập lại." });

            var product = db.Product.SingleOrDefault(p => p.productId == productId && p.status == "Available");
            if (product == null) return Json(new { success = false, message = "Sản phẩm không tồn tại hoặc đã hết hàng." });

            try
            {
                var cart = db.Cart.SingleOrDefault(c => c.accountId == account.accountId);
                if (cart == null)
                {
                    cart = new Cart { accountId = account.accountId, createdAt = DateTime.Now };
                    db.Cart.Add(cart);
                    db.SaveChanges();
                }

                var cartItem = db.CartItem.SingleOrDefault(ci => ci.cartId == cart.cartId && ci.productId == productId);

                if (cartItem != null)
                {
                    int newQuantity = cartItem.quantity + quantity;
                    if (newQuantity > product.stock)
                        return Json(new { success = false, message = $"Tổng số lượng vượt quá tồn kho hiện tại ({product.stock})." });
                    cartItem.quantity = newQuantity;
                }
                else
                {
                    if (quantity > product.stock)
                        return Json(new { success = false, message = $"Số lượng yêu cầu vượt quá tồn kho hiện tại ({product.stock})." });
                    cartItem = new CartItem { cartId = cart.cartId, productId = productId, quantity = quantity };
                    db.CartItem.Add(cartItem);
                }

                db.SaveChanges();
                int newCartCount = db.CartItem.Where(ci => ci.cartId == cart.cartId).Sum(ci => (int?)ci.quantity) ?? 0;

                return Json(new
                {
                    success = true,
                    message = "Sản phẩm đã được thêm vào giỏ hàng!",
                    count = newCartCount,
                    productName = product.name
                });
            }
            catch (Exception)
            {
                return Json(new { success = false, message = "Lỗi hệ thống khi thêm sản phẩm. Vui lòng thử lại." });
            }
        }

        // =================================================================
        // GET: Trang Thanh Toán (Checkout)
        // =================================================================
        [Authorize(Roles = "Customer")]
        public ActionResult Checkout(string items)
        {
            string username = User.Identity.Name;
            var account = db.Account.Include(a => a.UserProfile).SingleOrDefault(a => a.username == username);

            if (account == null)
            {
                FormsAuthentication.SignOut();
                return RedirectToAction("Login", "Account");
            }

            // Xử lý kiểm tra tồn kho và Items
            if (string.IsNullOrEmpty(items))
            {
                TempData["Error"] = "Vui lòng chọn ít nhất một sản phẩm để thanh toán.";
                return RedirectToAction("Index", "Cart");
            }
            List<int> selectedItemIds;
            try { selectedItemIds = items.Split(',').Select(idStr => int.Parse(idStr.Trim())).ToList(); }
            catch { TempData["Error"] = "Định dạng danh sách sản phẩm không hợp lệ."; return RedirectToAction("Index", "Cart"); }

            var selectedCartItems = db.CartItem.Include(ci => ci.Product.Brand).Include(ci => ci.Product)
                                     .Where(ci => selectedItemIds.Contains(ci.cartItemId)).ToList();

            if (!selectedCartItems.Any())
            {
                TempData["Error"] = "Không tìm thấy sản phẩm hợp lệ nào trong giỏ hàng.";
                return RedirectToAction("Index", "Cart");
            }

            // Kiểm tra Tồn kho
            foreach (var item in selectedCartItems)
            {
                if (item.quantity > item.Product.stock)
                {
                    TempData["Error"] = $"Sản phẩm '{item.Product.name}' không đủ tồn kho ({item.Product.stock}). Vui lòng điều chỉnh lại giỏ hàng.";
                    return RedirectToAction("Index", "Cart");
                }
            }

            // 1. Map Entity sang CartItemViewModel
            var checkoutItems = selectedCartItems.Select(ci => new CartItemViewModel
            {
                CartItemId = ci.cartItemId,
                ProductName = CleanProductName(ci.Product.name),
                BrandName = ci.Product.Brand.brandName,
                ImageUrl = ci.Product.imageUrl,
                Price = ci.Product.price,
                Quantity = ci.quantity,
                TotalPrice = ci.quantity * ci.Product.price,
                StockAvailable = ci.Product.stock
            }).ToList();

            // 2. MAP SANG OrderViewModel
            var userProfile = account.UserProfile.FirstOrDefault();
            decimal subtotal = checkoutItems.Sum(vm => vm.TotalPrice);
            decimal shippingFee = 30000;

            var orderViewModel = new OrderViewModel
            {
                CustomerName = userProfile?.name ?? "Khách hàng",
                CustomerPhone = userProfile?.phone,
                ShippingAddress = userProfile?.address ?? "Vui lòng cập nhật địa chỉ giao hàng",
                Subtotal = subtotal,
                ShippingFee = shippingFee,
                PaymentMethod = "COD", // Giá trị mặc định
                Items = checkoutItems
            };

            ViewBag.AvailableDiscounts = db.DiscountCode
                .Where(d => d.status == "Hoạt động" && (d.endDate == null || d.endDate >= DateTime.Today))
                .ToList();


            return View(orderViewModel);
        }

        // =================================================================
        // POST: Xử lý Đặt hàng và Tạo Order (ProcessOrder)
        // =================================================================
        [HttpPost]
        [Authorize(Roles = "Customer")]
        [ValidateAntiForgeryToken]
        public ActionResult ProcessOrder(OrderViewModel model)
        {
            if (!ModelState.IsValid)
            {
                TempData["Error"] = "Vui lòng chọn đầy đủ các thông tin thanh toán.";
                return RedirectToAction("Checkout", new { items = string.Join(",", model.Items.Select(i => i.CartItemId)) });
            }

            string username = User.Identity.Name;
            var account = db.Account.Include(a => a.UserProfile).SingleOrDefault(a => a.username == username);

            var cartItems = db.CartItem.Include(c => c.Product).Where(c => model.Items.Select(i => i.CartItemId).Contains(c.cartItemId)).ToList();

            if (cartItems == null || !cartItems.Any())
                return Json(new { success = false, message = "Giỏ hàng trống hoặc các mục đã chọn không hợp lệ!" });

            using (var transaction = db.Database.BeginTransaction())
            {
                try
                {
                    // 1. TẠO ORDER MỚI
                    var order = new Order
                    {
                        accountId = account.accountId,
                        orderDate = DateTime.Now,
                        status = "Pending",
                        shippingAddress = model.ShippingAddress,
                        shippingFee = model.ShippingFee,
                        totalAmount = model.FinalTotal,
                        paymentStatus = (model.PaymentMethod == "COD") ? "Unpaid" : "Processing",
                        note = $"Phương thức thanh toán: {model.PaymentMethod}"
                    };
                    db.Order.Add(order);
                    db.SaveChanges();

                    // 2. TẠO ORDER DETAILS VÀ DỌN GIỎ HÀNG
                    foreach (var item in cartItems)
                    {
                        var product = item.Product;
                        if (item.quantity > product.stock)
                        {
                            transaction.Rollback();
                            return Json(new { success = false, message = $"Sản phẩm {product.name} không đủ tồn kho ({product.stock}). Vui lòng điều chỉnh giỏ hàng." });
                        }

                        var detail = new OrderDetail
                        {
                            orderId = order.orderId,
                            productId = item.productId,
                            quantity = item.quantity,
                            unitPrice = product.price
                        };
                        db.OrderDetail.Add(detail);

                        db.CartItem.Remove(item);
                    }

                    db.SaveChanges();
                    transaction.Commit();

                    return Json(new { success = true, message = "Đặt hàng thành công! Đơn hàng đang chờ xử lý.", orderId = order.orderId });
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    return Json(new { success = false, message = $"Lỗi xử lý đơn hàng hệ thống: {ex.Message}" });
                }
            }
        }


        // =================================================================
        // CÁC ACTION AJAX KHÁC
        // =================================================================

        // AJAX GET: Lấy số lượng sản phẩm trong giỏ hàng (cho Header Badge)
        [AllowAnonymous]
        public JsonResult GetCartCount()
        {
            if (!User.Identity.IsAuthenticated)
                return Json(new { success = true, count = 0 }, JsonRequestBehavior.AllowGet);

            string username = User.Identity.Name;
            var account = db.Account.SingleOrDefault(a => a.username == username);

            if (account == null)
                return Json(new { success = true, count = 0 }, JsonRequestBehavior.AllowGet);

            var cartId = db.Cart.Where(c => c.accountId == account.accountId).Select(c => c.cartId).FirstOrDefault();

            if (cartId == 0)
                return Json(new { success = true, count = 0 }, JsonRequestBehavior.AllowGet);

            int count = db.CartItem.Where(ci => ci.cartId == cartId).Sum(ci => (int?)ci.quantity) ?? 0;
            return Json(new { success = true, count = count }, JsonRequestBehavior.AllowGet);
        }

        // AJAX POST: Cập nhật số lượng sản phẩm
        [HttpPost]
        public JsonResult UpdateQuantity(int cartItemId, int quantity)
        {
            if (quantity <= 0) return Json(new { success = false, message = "Số lượng phải lớn hơn 0." });
            var cartItem = db.CartItem.Include(ci => ci.Product).SingleOrDefault(ci => ci.cartItemId == cartItemId);
            if (cartItem == null) return Json(new { success = false, message = "Sản phẩm không tồn tại trong giỏ hàng." });
            if (quantity > cartItem.Product.stock) return Json(new { success = false, message = $"Số lượng vượt quá tồn kho hiện tại ({cartItem.Product.stock})." });

            cartItem.quantity = quantity;
            db.SaveChanges();

            decimal newTotal = cartItem.quantity * cartItem.Product.price;
            int cartCount = db.CartItem.Where(ci => ci.cartId == cartItem.cartId).Sum(ci => (int?)ci.quantity) ?? 0;

            return Json(new
            {
                success = true,
                message = "Đã cập nhật số lượng.",
                newTotal = string.Format("{0:N0}₫", newTotal),
                count = cartCount
            });
        }

        // AJAX POST: Xóa sản phẩm khỏi giỏ hàng
        [HttpPost]
        public JsonResult RemoveItem(int id)
        {
            var cartItem = db.CartItem.Find(id);
            if (cartItem == null) return Json(new { success = false, message = "Sản phẩm không tồn tại trong giỏ hàng." });

            try
            {
                db.CartItem.Remove(cartItem);
                db.SaveChanges();
                int cartCount = db.CartItem.Where(ci => ci.cartId == cartItem.cartId).Sum(ci => (int?)ci.quantity) ?? 0;
                return Json(new { success = true, message = "Đã xóa sản phẩm khỏi giỏ hàng.", count = cartCount });
            }
            catch (Exception)
            {
                return Json(new { success = false, message = "Lỗi hệ thống khi xóa sản phẩm." });
            }
        }

        // AJAX GET: Lấy danh sách mã giảm giá đang hoạt động
        [HttpGet]
        [Authorize(Roles = "Customer")]
        public JsonResult GetActiveVouchers()
        {
            var activeVouchers = db.DiscountCode
                                       .Where(d => d.status == "Hoạt động" && (d.endDate == null || d.endDate >= DateTime.Today))
                                       .Select(d => new
                                       {
                                           Code = d.code,
                                           Description = d.description,
                                           MinAmount = d.minOrderAmount
                                       })
                                       .ToList();

            return Json(activeVouchers, JsonRequestBehavior.AllowGet);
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