using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using MyStore.Areas.Admin.Filters;
using MyStore.Models;

namespace MyStore.Areas.Admin.Controllers
{
    [AdminAuthorize]
    public class HomeController : Controller
    {
        private MyStoreEntities db = new MyStoreEntities();

        // GET: Admin/Home
        public ActionResult Index()
        {
            ProductStatisticsViewModel viewModel = new ProductStatisticsViewModel();

            // Get statistics for each category
            var categories = db.Category.ToList();
            
            foreach (var category in categories)
            {
                var products = db.Product.Where(p => p.CategoryID == category.CategoryID).ToList();
                
                if (products.Any())
                {
                    CategoryStatistics stats = new CategoryStatistics
                    {
                        CategoryID = category.CategoryID,
                        CategoryName = category.CategoryName,
                        Quantity = products.Count,
                        HighestPrice = products.Max(p => p.ProductPrice),
                        LowestPrice = products.Min(p => p.ProductPrice),
                        AveragePrice = products.Average(p => p.ProductPrice)
                    };
                    viewModel.CategoryStatistics.Add(stats);
                }
            }

            // Get total products
            viewModel.TotalProducts = db.Product.Count();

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