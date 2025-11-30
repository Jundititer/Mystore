using System.Text;
using System.Web;
using System.Web.Mvc;

namespace MyStore
{
    public class FilterConfig
    {
        public static void RegisterGlobalFilters(GlobalFilterCollection filters)
        {
            filters.Add(new HandleErrorAttribute());
            filters.Add(new Utf8Attribute()); // Đảm bảo UTF-8 encoding
        }
    }

    // Filter để đảm bảo UTF-8 encoding
    public class Utf8Attribute : ActionFilterAttribute
    {
        public override void OnActionExecuting(ActionExecutingContext filterContext)
        {
            var response = filterContext.HttpContext.Response;
            response.ContentEncoding = Encoding.UTF8;
            response.Charset = "UTF-8";
            response.HeaderEncoding = Encoding.UTF8;
            
            base.OnActionExecuting(filterContext);
        }

        public override void OnResultExecuting(ResultExecutingContext filterContext)
        {
            var response = filterContext.HttpContext.Response;
            response.ContentEncoding = Encoding.UTF8;
            response.Charset = "UTF-8";
            response.HeaderEncoding = Encoding.UTF8;
            
            // Đảm bảo Content-Type header có charset
            if (response.ContentType != null && !response.ContentType.Contains("charset"))
            {
                response.ContentType = response.ContentType.Replace("; charset=utf-8", "") + "; charset=utf-8";
            }
            
            base.OnResultExecuting(filterContext);
        }
    }
}
