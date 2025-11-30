using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Net;
using System.Web.Mvc;
using MyStore.Models;

namespace MyStore.Controllers
{
    public class ProductsController : Controller
    {
        private MyStoreEntities db = new MyStoreEntities();

        // GET: Products/Details/5
        public ActionResult Details(int? id, int? topDealsPage)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(System.Net.HttpStatusCode.BadRequest);
            }

            Product product = db.Product.Include(p => p.Category).FirstOrDefault(p => p.ProductID == id);
            if (product == null)
            {
                return HttpNotFound();
            }

            ProductDetailViewModel viewModel = new ProductDetailViewModel
            {
                Product = product,
                TopDealsPage = topDealsPage ?? 1,
                TopDealsPageSize = 3
            };

            // Calculate total sold quantity
            viewModel.TotalSold = db.OrderDetail
                .Where(od => od.ProductID == product.ProductID)
                .Sum(od => (int?)od.Quantity) ?? 0;

            // Get related products (same category, exclude current product)
            viewModel.RelatedProducts = db.Product
                .Include(p => p.Category)
                .Where(p => p.CategoryID == product.CategoryID && p.ProductID != product.ProductID)
                .Take(10)
                .ToList();

            // Get Top Deals (best selling products)
            var productSales = db.OrderDetail
                .GroupBy(od => od.ProductID)
                .Select(g => new { ProductID = g.Key, TotalSold = g.Sum(od => od.Quantity) })
                .OrderByDescending(ps => ps.TotalSold)
                .Take(20)
                .Select(ps => ps.ProductID)
                .ToList();

            List<Product> topDealsList;
            if (productSales.Any())
            {
                // Create dictionary for ordering
                var orderDict = productSales
                    .Select((pid, index) => new { ProductID = pid, Order = index })
                    .ToDictionary(x => x.ProductID, x => x.Order);

                // Load products into memory first
                topDealsList = db.Product
                    .Include(p => p.Category)
                    .Where(p => productSales.Contains(p.ProductID))
                    .ToList()
                    .OrderBy(p => orderDict[p.ProductID])
                    .ToList();
            }
            else
            {
                // If no sales data, show newest products
                topDealsList = db.Product
                    .Include(p => p.Category)
                    .OrderByDescending(p => p.ProductID)
                    .ToList();
            }

            // Apply pagination for Top Deals in memory
            viewModel.TopDealsTotalCount = topDealsList.Count;
            viewModel.TopDealsTotalPages = (int)System.Math.Ceiling((double)viewModel.TopDealsTotalCount / viewModel.TopDealsPageSize);

            viewModel.TopDeals = topDealsList
                .Skip((viewModel.TopDealsPage - 1) * viewModel.TopDealsPageSize)
                .Take(viewModel.TopDealsPageSize)
                .ToList();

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

