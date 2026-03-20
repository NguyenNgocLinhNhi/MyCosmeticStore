using SkinLab.Models.DBContext;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Web.Mvc;

namespace SkinLab.Models.ViewModels
{
    public class HomeViewModel
    {
        // ... (GIỮ NGUYÊN)
        public List<MainCategoryViewModel> MainCategory { get; set; }
        public List<Product> FlashSaleProducts { get; set; }
        public List<Product> FeaturedProducts { get; set; }
        public List<Brand> FeaturedBrands { get; set; }
        public List<Review> RecentReviews { get; set; }
        public List<CategoryVM> Categories { get; set; }
        public List<BrandVM> Brands { get; set; }
        public List<BlogVM> Blogs { get; set; }
        public List<Product> NewProducts { get; set; }
        public List<Blog> Blog { get; set; }
    }

    // ======================
    // 🧴 PRODUCT (SẢN PHẨM)
    // ======================
    public class ProductVM
    {
        public int ProductId { get; set; }
        [Required(ErrorMessage = "Vui lòng nhập Tên sản phẩm.")]
        public string Name { get; set; }
        public string Description { get; set; }
        [Required(ErrorMessage = "Giá bán không được để trống.")]
        [Range(0.01, (double)decimal.MaxValue, ErrorMessage = "Giá bán phải lớn hơn 0.")]
        public decimal? Price { get; set; }
        [Required(ErrorMessage = "Vui lòng nhập Số lượng tồn.")]
        [Range(0, int.MaxValue, ErrorMessage = "Số lượng tồn không hợp lệ.")]
        public int? Stock { get; set; }
        public string ImageUrl { get; set; }
        public string Status { get; set; }
        [Required(ErrorMessage = "Vui lòng chọn Danh mục.")]
        public int? CategoryId { get; set; }
        [Required(ErrorMessage = "Vui lòng chọn Thương hiệu.")]
        public int? BrandId { get; set; }
        public string CategoryName { get; set; }
        public string BrandName { get; set; }
        public string CategoryAt { get; set; }
        public List<ProductVM> SelectedProducts { get; set; } = new List<ProductVM>();

        // BỔ SUNG: Giá vốn (Cost Price) cho tính toán lợi nhuận/Flash Sale
        public decimal? CostPrice { get; set; }
    }

    public class ProductListVM
    {
        // ... (GIỮ NGUYÊN)
        public string CategoryName { get; set; }
        public IEnumerable<ProductVM> Products { get; set; }
        public IEnumerable<CategoryVM> Categories { get; set; }
        public IEnumerable<BrandVM> Brands { get; set; }
        public int ProductId { get; internal set; }
        public string Name { get; internal set; }
        public decimal Price { get; internal set; }
        public int Stock { get; internal set; }
        public string ImageUrl { get; internal set; }
    }

    public class ProductDetailViewModel
    {
        // ... (GIỮ NGUYÊN)
        public Product Product { get; set; }
        public List<ProductImage> Images { get; set; }
        public List<Review> Reviews { get; set; }
        public List<Product> RelatedProducts { get; set; }
    }


    // ======================
    // 🏷️ CATEGORY (DANH MỤC)
    // ======================
    public class CategoryVM
    {
        public int categoryId { get; set; }
        public string categoryName { get; set; }
        public string description { get; set; }
        public DateTime? createdAt { get; set; }

        // BỔ SUNG: Trạng thái (Ví dụ: Active, Hidden)
        public string status { get; set; }
    }

    // ======================
    // 🏢 BRAND (THƯƠNG HIỆU)
    // ======================
    public class BrandVM
    {
        public int brandId { get; set; }
        public string brandName { get; set; }
        public string country { get; set; }
        public string description { get; set; }

        // BỔ SUNG: URL Logo (quan trọng cho hiển thị)
        public string LogoUrl { get; set; }
        // BỔ SUNG: Trạng thái (Ví dụ: Active, Hidden)
        public string status { get; set; }
    }

    // ======================
    // 🧾 ORDER (ĐƠN HÀNG)
    // ======================
    public class CustomerVM
    {
        // ... (GIỮ NGUYÊN)
        public string fullName { get; set; }
        public string phone { get; set; }
        public string email { get; set; }
        public string address { get; set; }
    }

    public class OrderVM
    {
        // ... (GIỮ NGUYÊN)
        public int orderId { get; set; }
        public string CustomerName { get; set; }
        public string CustomerPhone { get; set; }
        public string CustomerEmail { get; set; }
        public string ShippingAddress { get; set; }
        public DateTime? createdAt { get; set; }
        public string status { get; set; }
        public decimal? totalAmount { get; set; }
        public List<OrderDetailVM> Details { get; set; }
    }
    // --- Bạn cần thêm ViewModel này vào thư mục ViewModels ---

    public class CategorySwapVM
    {
        public int CategoryIdToDelete { get; set; }
        public string CategoryName { get; set; }
        public int ProductCount { get; set; }

        // Thuộc tính để nhận CategoryId mới từ form
        public int? NewCategoryId { get; set; }

        // Danh sách sản phẩm bị ảnh hưởng (dùng cho hiển thị)
        public List<ProductVM> ProductsAffected { get; set; }

        // SelectList cho Dropdown (sẽ được tải trong Controller)
        public SelectList AvailableCategories { get; set; }
    }
    public class OrderDetailVM
    {
        // ... (GIỮ NGUYÊN)
        public int orderDetailId { get; set; }
        public int? orderId { get; set; }
        public int? productId { get; set; }
        public int quantity { get; set; }
        public decimal price { get; set; }
        public string ProductName { get; set; }
        public string ImageUrl { get; set; }
    }

    // ======================
    // 📰 BLOG (TIN TỨC)
    // ======================
    public class BlogVM
    {
        public int blogId { get; set; }
        public int BlogId { get; internal set; }
        public string title { get; set; }
        public string Title { get; internal set; }
        public string content { get; set; }
        public string author { get; set; }
        public DateTime? createdAt { get; set; }
        public string imageUrl { get; set; }
        public string ImageUrl { get; internal set; }
        public string status { get; set; }
        public string CategoryNames { get; set; }
        public List<int> SelectedCategoryIds { get; internal set; }

        // BỔ SUNG: Tóm tắt nội dung (dùng cho danh sách/widget)
        public string summary { get; set; }
        public string Summary { get; internal set; }
    }

    // ======================
    // 📊 DASHBOARD (THỐNG KÊ) - ĐÃ BỔ SUNG THEO YÊU CẦU TRƯỚC
    // ======================
    public class DashboardVM
    {
        public int TotalProducts { get; set; }
        public int TotalOrders { get; set; }
        public int TotalCustomers { get; set; }
        public decimal TotalRevenue { get; set; }

        public List<ChartDataVM> RevenueByDate { get; set; } = new List<ChartDataVM>();
        public List<RevenueItem> RevenueChart { get; set; }
        public List<OrderVM> RecentOrders { get; set; }
        public List<BlogVM> RecentBlogs { get; set; }
        public List<LoyaltyVM> CustomerLoyaltySummary { get; set; }

        // Đã thêm:
        public List<ProductVM> TopProducts { get; set; }
        public List<ProductVM> LowStockProducts { get; set; }
    }

    public class ChartDataVM
    {
        // ... (GIỮ NGUYÊN)
        public string Date { get; set; }
        public decimal Value { get; set; }
    }

    // ======================
    // 👤 ACCOUNT (TÀI KHOẢN)
    // ======================
    public class AccountVM
    {
        // ... (GIỮ NGUYÊN)
        public int accountId { get; set; }
        public string username { get; set; }
        public string email { get; set; }
        public string role { get; set; }
        public string status { get; set; }
        public string description { get; set; }
        public DateTime? createdAt { get; set; }
        public string CustomerName { get; set; }
        public string CustomerPhone { get; set; }
        public string CustomerAddress { get; set; }
        public DateTime? CustomerBirthDate { get; set; }
    }

    public class RevenueItem
    {
        // ... (GIỮ NGUYÊN)
        public string Month { get; set; }
        public decimal Revenue { get; set; }
        public string Date { get; set; }
        public decimal Value { get; set; }
    }


    // 💎 LOYALTY KHÁCH HÀNG THÂN THIẾT
    public class LoyaltyVM
    {
        // ... (GIỮ NGUYÊN)
        public string CustomerName { get; set; }
        public int TotalPoints { get; set; }
        public string CurrentTier { get; set; }
        public double TierDiscount { get; set; }
    }

    public class TopProductVM
    {
        // ... (GIỮ NGUYÊN)
        public string ProductName { get; set; }
        public int TotalSold { get; set; }
    }
    public class CartItemViewModel
    {
        // ... (GIỮ NGUYÊN)
        public int CartItemId { get; set; }
        public int ProductId { get; set; }
        public string ProductName { get; set; }
        public string BrandName { get; set; }
        public string ImageUrl { get; set; }
        public decimal Price { get; set; }
        [Range(1, 100, ErrorMessage = "Số lượng phải lớn hơn 0.")]
        public int Quantity { get; set; }
        public decimal TotalPrice { get; set; }
        public int StockAvailable { get; set; }
        public bool IsOutOfStock => StockAvailable < Quantity;
    }
    // ===================================
    // 📖 LOOKBOOK (BỘ SƯU TẬP)
    // ===================================
    public class LookbookVM
    {
        // ... (GIỮ NGUYÊN)
        public int lookbookId { get; set; }
        public string lookbookName { get; set; }
        public string description { get; set; }
        public string imageUrl { get; set; }
        public string status { get; set; }
        public string CreatedByUsername { get; set; }
        public DateTime? createdDate { get; set; }
        public List<int> SelectedProductIds { get; set; }
        public List<string> ProductNames { get; set; }
    }


    public class LookbookEditVM
    {
        // ... (GIỮ NGUYÊN)
        public int LookbookId { get; set; }
        [Required(ErrorMessage = "Vui lòng nhập Tên Lookbook.")]
        [StringLength(200, ErrorMessage = "Tên Lookbook không được vượt quá 200 ký tự.")]
        [Display(Name = "Tên Lookbook")]
        public string Name { get; set; }
        [StringLength(1000, ErrorMessage = "Mô tả không được vượt quá 1000 ký tự.")]
        [Display(Name = "Mô tả")]
        public string Description { get; set; }
        [Display(Name = "Ảnh đại diện (URL)")]
        public string ImageUrl { get; set; }
        [Required(ErrorMessage = "Vui lòng chọn Trạng thái.")]
        [Display(Name = "Trạng thái")]
        public string Status { get; set; }
        public int CreatedBy { get; set; }
        [Display(Name = "Sản phẩm trong Bộ sưu tập")]
        public List<int> SelectedProductIds { get; set; } = new List<int>();
        public string CreatedByUsername { get; set; }
        public DateTime? CreatedDate { get; set; }
    }
    public class LookbookProuduct
    {
        // ... (GIỮ NGUYÊN)
        public int lookbookId { get; set; }
        public int productId { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public decimal Price { get; set; }
        public string ImageUrl { get; set; }
        public string Status { get; set; }
        public string CategoryName { get; set; }
        public string BrandName { get; set; }
        public string lookbookName { get; set; }
        public string lookbookDescription { get; set; }
        public string lookbookImageUrl { get; set; }
        public string lookbookStatus { get; set; }
        public DateTime? lookbookCreatedDate { get; set; }
        public int CreatedBy { get; set; }
        public string CreatedByUsername { get; set; }
        public int lookbookProuductId { get; set; }
        public int LookbookId { get; set; }
        public int ProductId { get; set; }
        public string ProductName { get; set; }
        public string ProductDescription { get; set; }
        public decimal ProductPrice { get; set; }
        public string ProductImageUrl { get; set; }
        public string ProductStatus { get; set; }
        public string ProductType { get; set; } = string.Empty;
        public string ProductUrl { get; set; } = string.Empty;
        public int Stock { get; set; }
        public int Add { get; set; }
        public virtual Lookbook Lookbook { get; set; }
    }

    // ===================================
    // 🚚 WAREHOUSE TRANSACTION (NHẬP/XUẤT KHO)
    // ===================================
    public class WarehouseTransactionVM
    {
        // ... (GIỮ NGUYÊN)
        public int transactionId { get; set; }
        [Required(ErrorMessage = "Vui lòng chọn Kho hàng.")]
        [Display(Name = "Kho Hàng")]
        public int? warehouseId { get; set; }
        [Required(ErrorMessage = "Vui lòng chọn Loại giao dịch.")]
        [Display(Name = "Loại Giao Dịch")]
        public string transactionType { get; set; }
        [Required(ErrorMessage = "Vui lòng chọn Người thực hiện.")]
        [Display(Name = "Người Thực Hiện")]
        public int? createdByAccountId { get; set; }
        [Display(Name = "Ghi Chú")]
        public string notes { get; set; }
        [Display(Name = "Ngày Giao Dịch")]
        [DataType(DataType.DateTime)]
        [DisplayFormat(DataFormatString = "{0:dd/MM/yyyy HH:mm}", ApplyFormatInEditMode = true)]
        public DateTime? transactionDate { get; set; } = DateTime.Now;
        public string WarehouseName { get; set; }
        public string CreatedByUsername { get; set; }
        public decimal TotalCost { get; set; }
        public List<TransactionDetailVM> Details { get; set; }
    }

    // ===================================
    // 📄 TRANSACTION DETAIL (CHI TIẾT GIAO DỊCH)
    // ===================================
    public class TransactionDetailVM
    {
        // ... (GIỮ NGUYÊN)
        public int detailId { get; set; }
        public int transactionId { get; set; }
        [Required(ErrorMessage = "Vui lòng chọn Sản phẩm.")]
        [Display(Name = "Sản Phẩm")]
        public int? productId { get; set; }
        [Required(ErrorMessage = "Vui lòng nhập Số lượng.")]
        [Range(1, int.MaxValue, ErrorMessage = "Số lượng phải lớn hơn 0.")]
        [Display(Name = "Số Lượng")]
        public int quantity { get; set; }
        [Required(ErrorMessage = "Vui lòng nhập Đơn giá.")]
        [Range(0.01, (double)decimal.MaxValue, ErrorMessage = "Đơn giá phải lớn hơn 0.")]
        [Display(Name = "Đơn Giá")]
        public decimal unitPrice { get; set; }
        public string ProductName { get; set; }
        public string ProductSKU { get; set; }
    }

    public class AboutViewModel
    {
        // ... (GIỮ NGUYÊN)
        public List<Product> FeaturedProducts { get; set; }
    }
    public class MainCategoryViewModel
    {
        // ... (GIỮ NGUYÊN)
        public int categoryId { get; set; }
        public string name { get; set; }
        public string IconClass { get; set; }
    }

    public class ImportDetailVM
    {
        public int ProductId { get; set; }
        public decimal Quantity { get; set; }
        public decimal UnitCost { get; set; }
    }

    public class ImportReceiptVM // ViewModel cho toàn bộ form
    {
        public int SupplierId { get; set; }
        public string Note { get; set; }
        public decimal TotalAmount { get; set; }

        // Thuộc tính quan trọng: Phải có tên "Details" để khớp với JS
        public List<ImportDetailVM> Details { get; set; }
    }

    public class BlogDetailViewModel
    {
        // Bài viết chính (Entity)
        public Blog Blog { get; set; }

        // Tên tác giả (đã được làm sạch)
        public string AuthorName { get; set; }

        // Danh sách các bài viết gợi ý (dùng BlogVM)
        public List<BlogVM> RelatedBlogs { get; set; } = new List<BlogVM>();
    }
    }