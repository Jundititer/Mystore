using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using MyStore.Models;

namespace MyStore.Controllers
{
    public class HomeController : Controller
    {
        private MyStoreEntities db = new MyStoreEntities();

        public ActionResult Index(string search, int? page)
        {
            HomeViewModel viewModel = new HomeViewModel
            {
                SearchTerm = search,
                Page = page ?? 1,
                PageSize = 10
            };

            // Get all products with Category included
            var allProducts = db.Product.Include(p => p.Category).AsQueryable();

            // Apply search filter if provided
            if (!string.IsNullOrEmpty(viewModel.SearchTerm))
            {
                string searchTerm = viewModel.SearchTerm.Trim();
                allProducts = allProducts.Where(p =>
                    p.ProductName.Contains(searchTerm) ||
                    (p.ProductDescription != null && p.ProductDescription.Contains(searchTerm)) ||
                    p.Category.CategoryName.Contains(searchTerm));
            }

            // Get product sales count (from OrderDetail)
            var productSales = db.OrderDetail
                .GroupBy(od => od.ProductID)
                .Select(g => new { ProductID = g.Key, TotalSold = g.Sum(od => od.Quantity) })
                .ToList();

            // Get all products as list first (to work in memory)
            var allProductsListForFeatured = allProducts.ToList();
            var allProductIdsForFeatured = allProductsListForFeatured.Select(p => p.ProductID).ToList();

            // Get featured products (Top 10 most sold) - apply search filter if provided
            var featuredProductIds = productSales
                .Where(ps => allProductIdsForFeatured.Contains(ps.ProductID))
                .OrderByDescending(ps => ps.TotalSold)
                .Take(10)
                .Select(ps => ps.ProductID)
                .ToList();

            if (featuredProductIds.Any())
            {
                // Create a dictionary for ordering by sales rank
                var featuredOrderDict = featuredProductIds
                    .Select((id, index) => new { ProductID = id, Order = index })
                    .ToDictionary(x => x.ProductID, x => x.Order);

                viewModel.FeaturedProducts = allProductsListForFeatured
                    .Where(p => featuredProductIds.Contains(p.ProductID))
                    .OrderBy(p => featuredOrderDict[p.ProductID])
                    .Take(10)
                    .ToList();
            }
            else
            {
                // If no sales data, show top 10 products by ID (newest) - apply search filter if provided
                viewModel.FeaturedProducts = allProductsListForFeatured
                    .OrderByDescending(p => p.ProductID)
                    .Take(10)
                    .ToList();
            }

            // Get least sold products (20 products with least sales or no sales)
            // First, get all products as list to work in memory
            var allProductsList = allProducts.ToList();
            var allProductIds = allProductsList.Select(p => p.ProductID).ToList();

            // Get product IDs with sales, ordered by least sold
            var leastSoldProductIds = productSales
                .Where(ps => allProductIds.Contains(ps.ProductID))
                .OrderBy(ps => ps.TotalSold)
                .Take(20)
                .Select(ps => ps.ProductID)
                .ToList();

            // Add products with no sales
            var productsWithNoSales = allProductIds
                .Where(id => !productSales.Any(ps => ps.ProductID == id))
                .Take(20 - leastSoldProductIds.Count)
                .ToList();

            leastSoldProductIds.AddRange(productsWithNoSales);

            // Filter and order products in memory
            List<Product> productList;
            if (leastSoldProductIds.Any())
            {
                // Create a dictionary for ordering
                var orderDict = leastSoldProductIds
                    .Select((id, index) => new { ProductID = id, Order = index })
                    .ToDictionary(x => x.ProductID, x => x.Order);

                productList = allProductsList
                    .Where(p => leastSoldProductIds.Contains(p.ProductID))
                    .OrderBy(p => orderDict[p.ProductID])
                    .ToList();
            }
            else
            {
                // If no sales data, show products ordered by ID
                productList = allProductsList.OrderBy(p => p.ProductID).ToList();
            }

            // Get total count for pagination
            viewModel.TotalCount = productList.Count;
            viewModel.TotalPages = (int)Math.Ceiling((double)viewModel.TotalCount / viewModel.PageSize);

            // Apply pagination in memory
            viewModel.Products = productList
                .Skip((viewModel.Page - 1) * viewModel.PageSize)
                .Take(viewModel.PageSize)
                .ToList();

            // Load categories for search dropdown
            viewModel.Categories = new SelectList(db.Category, "CategoryID", "CategoryName");

            return View(viewModel);
        }

        public ActionResult About()
        {
            ViewBag.Message = "Your application description page.";
            return View();
        }

        public ActionResult Contact()
        {
            ViewBag.Message = "Your contact page.";
            return View();
        }

        public ActionResult AllProducts(string search, int? categoryId, int? page, string sortBy, string sortOrder, decimal? minPrice, decimal? maxPrice)
        {
            HomeViewModel viewModel = new HomeViewModel
            {
                SearchTerm = search,
                Page = page ?? 1,
                PageSize = 12,
                SortBy = string.IsNullOrEmpty(sortBy) ? "newest" : sortBy,
                SortOrder = string.IsNullOrEmpty(sortOrder) ? "desc" : sortOrder,
                MinPrice = minPrice,
                MaxPrice = maxPrice
            };

            // Get all products with Category included
            var allProducts = db.Product.Include(p => p.Category).AsQueryable();

            // Apply category filter if provided
            if (categoryId.HasValue)
            {
                allProducts = allProducts.Where(p => p.CategoryID == categoryId.Value);
            }

            // Apply search filter if provided
            if (!string.IsNullOrEmpty(viewModel.SearchTerm))
            {
                string searchTerm = viewModel.SearchTerm.Trim();
                allProducts = allProducts.Where(p =>
                    p.ProductName.Contains(searchTerm) ||
                    (p.ProductDescription != null && p.ProductDescription.Contains(searchTerm)) ||
                    p.Category.CategoryName.Contains(searchTerm));
            }

            // Apply price filter if provided
            if (viewModel.MinPrice.HasValue)
            {
                allProducts = allProducts.Where(p => p.ProductPrice >= viewModel.MinPrice.Value);
            }
            if (viewModel.MaxPrice.HasValue)
            {
                allProducts = allProducts.Where(p => p.ProductPrice <= viewModel.MaxPrice.Value);
            }

            // Apply sorting
            switch (viewModel.SortBy.ToLower())
            {
                case "price":
                    allProducts = viewModel.SortOrder == "asc"
                        ? allProducts.OrderBy(p => p.ProductPrice)
                        : allProducts.OrderByDescending(p => p.ProductPrice);
                    break;
                case "name":
                    allProducts = viewModel.SortOrder == "asc"
                        ? allProducts.OrderBy(p => p.ProductName)
                        : allProducts.OrderByDescending(p => p.ProductName);
                    break;
                case "oldest":
                    allProducts = allProducts.OrderBy(p => p.ProductID);
                    break;
                case "newest":
                default:
                    allProducts = allProducts.OrderByDescending(p => p.ProductID);
                    break;
            }

            // Get total count
            viewModel.TotalCount = allProducts.Count();
            viewModel.TotalPages = (int)Math.Ceiling((double)viewModel.TotalCount / viewModel.PageSize);

            // Apply pagination
            viewModel.Products = allProducts
                .Skip((viewModel.Page - 1) * viewModel.PageSize)
                .Take(viewModel.PageSize)
                .ToList();

            // Load categories for filter - ensure selected value is preserved
            // Get categoryId from parameter or query string
            int? selectedCategoryId = categoryId;
            if (!selectedCategoryId.HasValue && !string.IsNullOrEmpty(Request.QueryString["categoryId"]))
            {
                int parsedCategoryId;
                if (int.TryParse(Request.QueryString["categoryId"], out parsedCategoryId))
                {
                    selectedCategoryId = parsedCategoryId;
                }
            }

            // Clear and set categoryId in ViewData to ensure DropDownList picks it up
            ViewData.Remove("categoryId");
            if (selectedCategoryId.HasValue)
            {
                ViewData["categoryId"] = selectedCategoryId.Value;
            }
            else
            {
                // Set to null explicitly to show "Tất cả danh mục"
                ViewData["categoryId"] = null;
            }

            viewModel.Categories = new SelectList(db.Category, "CategoryID", "CategoryName", selectedCategoryId);

            return View(viewModel);
        }

        public ActionResult Promotions(int? page, string sortBy, string sortOrder, decimal? minPrice, decimal? maxPrice)
        {
            HomeViewModel viewModel = new HomeViewModel
            {
                Page = page ?? 1,
                PageSize = 12,
                SortBy = string.IsNullOrEmpty(sortBy) ? "newest" : sortBy,
                SortOrder = string.IsNullOrEmpty(sortOrder) ? "desc" : sortOrder,
                MinPrice = minPrice,
                MaxPrice = maxPrice
            };

            try
            {
                // Get all products first
                var allProducts = db.Product.Include(p => p.Category).AsQueryable();

                // Check if we have products
                if (!allProducts.Any())
                {
                    viewModel.TotalCount = 0;
                    viewModel.TotalPages = 0;
                    viewModel.Products = new List<Product>();
                    viewModel.Categories = new SelectList(db.Category, "CategoryID", "CategoryName");
                    return View(viewModel);
                }

                // Get products with discount - show products with price less than average price * 1.2
                // This ensures we show products that are relatively cheaper (on sale)
                var avgPrice = db.Product.Average(p => (double?)p.ProductPrice) ?? 0;

                IQueryable<Product> promotionProducts;
                if (avgPrice > 0)
                {
                    promotionProducts = allProducts
                        .Where(p => p.ProductPrice < (decimal)avgPrice * 1.2m);
                }
                else
                {
                    promotionProducts = allProducts;
                }

                // Apply price filter if provided
                if (viewModel.MinPrice.HasValue)
                {
                    promotionProducts = promotionProducts.Where(p => p.ProductPrice >= viewModel.MinPrice.Value);
                }
                if (viewModel.MaxPrice.HasValue)
                {
                    promotionProducts = promotionProducts.Where(p => p.ProductPrice <= viewModel.MaxPrice.Value);
                }

                // Apply sorting
                switch (viewModel.SortBy.ToLower())
                {
                    case "price":
                        promotionProducts = viewModel.SortOrder == "asc"
                            ? promotionProducts.OrderBy(p => p.ProductPrice)
                            : promotionProducts.OrderByDescending(p => p.ProductPrice);
                        break;
                    case "name":
                        promotionProducts = viewModel.SortOrder == "asc"
                            ? promotionProducts.OrderBy(p => p.ProductName)
                            : promotionProducts.OrderByDescending(p => p.ProductName);
                        break;
                    case "oldest":
                        promotionProducts = promotionProducts.OrderBy(p => p.ProductID);
                        break;
                    case "newest":
                    default:
                        promotionProducts = promotionProducts.OrderByDescending(p => p.ProductID);
                        break;
                }

                viewModel.TotalCount = promotionProducts.Count();
                viewModel.TotalPages = (int)Math.Ceiling((double)viewModel.TotalCount / viewModel.PageSize);

                viewModel.Products = promotionProducts
                    .Skip((viewModel.Page - 1) * viewModel.PageSize)
                    .Take(viewModel.PageSize)
                    .ToList();

                viewModel.Categories = new SelectList(db.Category, "CategoryID", "CategoryName");
            }
            catch (Exception)
            {
                // If any error occurs, return empty view
                viewModel.TotalCount = 0;
                viewModel.TotalPages = 0;
                viewModel.Products = new List<Product>();
                viewModel.Categories = new SelectList(db.Category, "CategoryID", "CategoryName");
            }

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
