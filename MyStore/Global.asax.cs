using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using System.Web.Optimization;
using System.Web.Routing;

namespace MyStore
{
    public class MvcApplication : System.Web.HttpApplication
    {
        protected void Application_Start()
        {
            AreaRegistration.RegisterAllAreas();
            FilterConfig.RegisterGlobalFilters(GlobalFilters.Filters);
            RouteConfig.RegisterRoutes(RouteTable.Routes);
            BundleConfig.RegisterBundles(BundleTable.Bundles);
        }

        protected void Application_BeginRequest(object sender, EventArgs e)
        {
            // Đảm bảo encoding UTF-8 cho tất cả request và response
            Response.ContentEncoding = System.Text.Encoding.UTF8;
            Response.Charset = "UTF-8";
            Response.HeaderEncoding = System.Text.Encoding.UTF8;
            if (Request != null)
            {
                Request.ContentEncoding = System.Text.Encoding.UTF8;
            }
        }

        protected void Application_PreSendRequestHeaders(object sender, EventArgs e)
        {
            // Đảm bảo header được set đúng trước khi gửi response
            if (Response != null && !Response.HeadersWritten)
            {
                Response.ContentEncoding = System.Text.Encoding.UTF8;
                Response.Charset = "UTF-8";
                
                // Set Content-Type với charset
                if (Response.ContentType != null)
                {
                    if (!Response.ContentType.Contains("charset"))
                    {
                        Response.ContentType = Response.ContentType + "; charset=utf-8";
                    }
                }
                else
                {
                    Response.ContentType = "text/html; charset=utf-8";
                }
            }
        }
    }
}
