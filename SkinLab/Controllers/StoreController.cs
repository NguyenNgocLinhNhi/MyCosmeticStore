using SkinLab.Models.DBContext;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Text.RegularExpressions;
using System.Web.Mvc;
using System.Web.Security;

namespace SkinLab.Controllers
{
    public class StoreController : Controller
    {
        private MyPhamStoreEntities db = new MyPhamStoreEntities();
        private const int PageSize = 15;

        // Đặt hàm này trong StoreController.cs, bên ngoài các Action
        private string CleanProductName(string name)
        {
            if (name == null) return "";
            // Ví dụ về logic làm sạch
            return name.Replace("Sản phẩm", "").Replace("Sản phẩm", "").Trim();
        }

        // GET: Store/Products
        public ActionResult Products(int? id, bool? sale, bool? isHot, string search, int? lookbookId, int page = 1)
        {
            ViewBag.Title = "Sản phẩm";
            IQueryable<Product> products = db.Product
                                                .Include(p => p.Brand)
                                                .Include(p => p.Category)
                                                .Where(p => p.status == "Available");

            // 1. Lọc theo Danh mục
            if (id.HasValue)
            {
                products = products.Where(p => p.categoryId == id.Value);
                ViewBag.CurrentCategory = db.Category.Find(id.Value)?.name;
            }

            // 2. Lọc theo Đang SALE
            if (sale.HasValue && sale.Value)
            {
                // Giả định sale khi giá bán < giá vốn.
                products = products.Where(p => p.costPrice.HasValue && p.price < p.costPrice.Value);
                ViewBag.FilterType = "Đang Sale";
            }

            // 3. Lọc theo Sản phẩm HOT (Giả định, cần thêm trường isHot trong DB)
            if (isHot.HasValue && isHot.Value)
            {
                // GIẢ ĐỊNH: Lọc sản phẩm có lượt xem (views) cao nhất
                products = products.Include(p => p.ProductRanking)
                                   .OrderByDescending(p => p.ProductRanking.purchases);
                ViewBag.FilterType = "Sản phẩm Hot";
            }

            // 4. Tìm kiếm
            if (!string.IsNullOrEmpty(search))
            {
                products = products.Where(p => p.name.Contains(search) || p.description.Contains(search));
                ViewBag.SearchQuery = search;
            }

            // 5. LỌC THEO LOOKBOOK ID (MỚI)
            if (lookbookId.HasValue)
            {
                // Truy vấn bảng trung gian LookbookProduct
                products = products.Where(p => p.Lookbook.Any(lp => lp.lookbookId == lookbookId.Value));

                // Tên Lookbook để hiển thị trên tiêu đề trang
                ViewBag.FilterType = db.Lookbook.Find(lookbookId.Value)?.lookbookName ?? "Bộ sưu tập";
            }

            // Xử lý Phân trang
            int totalProducts = products.Count();
            int totalPages = (int)Math.Ceiling((double)totalProducts / PageSize);
            page = Math.Max(1, Math.Min(page, totalPages > 0 ? totalPages : 1)); // Đảm bảo page hợp lệ

            var productList = products.OrderBy(p => p.name)
                                      .Skip((page - 1) * PageSize)
                                      .Take(PageSize)
                                      .ToList();
            productList.ForEach(p => p.name = CleanProductName(p.name));

            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = totalPages;
            ViewBag.TotalProducts = totalProducts;
            ViewBag.QueryString = Request.QueryString; // Dùng cho phân trang

            ViewBag.Categories = db.Category.ToList();
            ViewBag.Brands = db.Brand.ToList();

            return View(productList);
        }

        // GET: Store/Details/5
        public ActionResult Details(int id)
        {
            // Cần đảm bảo rằng hàm CleanProductName được định nghĩa trong Controller của bạn.
            // private string CleanProductName(string name) { return name.Replace("Sản phẩm", "").Trim(); } 

            var product = db.Product
                .Include(p => p.Brand)
                .Include(p => p.Category)

                // Tải các đánh giá và thông tin người dùng liên quan
                // SỬA: Đảm bảo sử dụng tên Namespace chính xác nếu cần (ví dụ: r.Account.UserProfile.FirstOrDefault())
                // Nếu Account có một UserProfile (One-to-One), EF có thể tạo nó dưới dạng ICollection/HashSet.
                .Include(p => p.Review.Select(r => r.Account.UserProfile))

                // 🔥 ĐÃ XÓA: .Include(p => p.imageUrl) <--- Gây lỗi, vì nó là thuộc tính scalar

                .FirstOrDefault(p => p.productId == id && p.status == "Available");

            if (product == null)
            {
                return HttpNotFound();
            }

            // 🔥 LƯU Ý: Đảm bảo hàm này tồn tại nếu bạn đang gọi nó.
            // product.name = CleanProductName(product.name); 

            ViewBag.Title = product.name;
            return View(product);
        }

       

        // AJAX POST: Thêm sản phẩm vào giỏ hàng
        [HttpPost]
        [Authorize(Roles = "Customer")]
        public ActionResult AddToCart(int productId, int quantity = 1)
        {
            if (quantity <= 0)
                return Json(new { success = false, message = "Số lượng không hợp lệ." });

            string username = User.Identity.Name;
            var account = db.Account.SingleOrDefault(a => a.username == username);

            if (account == null)
                return Json(new { success = false, message = "Lỗi xác thực người dùng." });

            var cart = db.Cart.SingleOrDefault(c => c.accountId == account.accountId);
            if (cart == null)
            {
                cart = new Cart { accountId = account.accountId, createdAt = DateTime.Now };
                db.Cart.Add(cart);
                db.SaveChanges();
            }

            var cartItem = db.CartItem.SingleOrDefault(ci => ci.cartId == cart.cartId && ci.productId == productId);
            var productStock = db.Product.Find(productId)?.stock ?? 0;

            if (cartItem != null)
            {
                // Kiểm tra vượt quá tồn kho khi cập nhật
                if (cartItem.quantity + quantity > productStock)
                    return Json(new { success = false, message = "Số lượng đặt vượt quá tồn kho!" });

                cartItem.quantity += quantity;
            }
            else
            {
                // Kiểm tra vượt quá tồn kho khi thêm mới
                if (quantity > productStock)
                    return Json(new { success = false, message = "Sản phẩm không đủ hàng." });

                cartItem = new CartItem { cartId = cart.cartId, productId = productId, quantity = quantity };
                db.CartItem.Add(cartItem);
            }

            db.SaveChanges();

            int cartCount = db.CartItem.Where(ci => ci.cartId == cart.cartId).Sum(ci => (int?)ci.quantity) ?? 0;
            return Json(new { success = true, message = "Đã thêm vào giỏ hàng!", count = cartCount });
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