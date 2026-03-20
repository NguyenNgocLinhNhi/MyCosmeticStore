using SkinLab.Models.DBContext;
using System;
using System.Linq;
using System.Security.Principal;
using System.Web; // Đảm bảo System.Web được sử dụng
using System.Web.Mvc;
using System.Web.Optimization;
using System.Web.Routing;
using System.Web.Security;

namespace SkinLab
{
    public class MvcApplication : System.Web.HttpApplication
    {
        protected void Application_Start()
        {
            // [VỊ TRÍ 1] KHỞI TẠO HỆ THỐNG
            AreaRegistration.RegisterAllAreas();
            FilterConfig.RegisterGlobalFilters(GlobalFilters.Filters);
            RouteConfig.RegisterRoutes(RouteTable.Routes);
            BundleConfig.RegisterBundles(BundleTable.Bundles);
        }

        // [VỊ TRÍ 2] XÁC THỰC VÀ GÁN VAI TRÒ (ROLE) CHO USER
        protected void Application_AuthenticateRequest(object sender, EventArgs e)
        {
            // 1. Kiểm tra xem người dùng có được xác thực bằng Forms Authentication không
            if (Context.User != null && Context.User.Identity.IsAuthenticated)
            {
                FormsIdentity id = Context.User.Identity as FormsIdentity;

                if (id != null)
                {
                    FormsAuthenticationTicket ticket = id.Ticket;
                    string username = ticket.Name;

                    // LƯU Ý: Khởi tạo DbContext trong scope ngắn
                    using (var db = new MyPhamStoreEntities())
                    {
                        // 2. Tải tài khoản để lấy vai trò (Role)
                        var userAccount = db.Account.SingleOrDefault(a => a.username == username);

                        if (userAccount != null)
                        {
                            string role = userAccount.role;

                            // 3. GÁN PRINCIPAL MỚI (CHỨA ROLE)
                            // Điều này cho phép [Authorize(Roles = "Admin")] hoạt động
                            Context.User = new GenericPrincipal(id, new string[] { role });
                        }
                        // Nếu userAccount là null (ràng buộc lỗi), người dùng vẫn đăng nhập nhưng không có role
                    }
                }
            }
        }
    }
}