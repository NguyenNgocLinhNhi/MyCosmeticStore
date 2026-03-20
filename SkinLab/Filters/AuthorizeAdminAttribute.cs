using System.Web;
using System.Web.Mvc;
using SkinLab.Models;
using SkinLab.Models.DBContext;

namespace SkinLab.Filters
{
    public class AuthorizeAdmin : AuthorizeAttribute
    {
        protected override bool AuthorizeCore(HttpContextBase httpContext)
        {
            if (httpContext == null)
                return false;

            // Lấy người dùng hiện tại từ session
            var user = httpContext.Session["User"] as Account;
            if (user == null)
                return false;

            // Kiểm tra vai trò
            return user.role != null && user.role.ToLower() == "admin";
        }

        protected override void HandleUnauthorizedRequest(AuthorizationContext filterContext)
        {
            // Nếu chưa đăng nhập → về trang Login
            filterContext.Result = new RedirectResult("~/Account/Login");
        }

    

}
}
