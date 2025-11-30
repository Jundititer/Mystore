using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;
using MyStore.Models;

namespace MyStore.Controllers
{
    public class CartController : Controller
    {
        private MyStoreEntities db = new MyStoreEntities();
        // GET: Cart/GetCartService
        // Service method to get cart service (can be used for API or AJAX calls)
        public JsonResult GetCartService()
        {
            var cart = GetCart();
            var cartCount = cart.Sum(c => c.Quantity);
            var cartTotal = cart.Sum(c => c.SubTotal);

            return Json(new
            {
                success = true,
                cartCount = cartCount,
                cartTotal = cartTotal,
                items = cart.Select(c => new
                {
                    productId = c.ProductID,
                    productName = c.ProductName,
                    price = c.ProductPrice,
                    quantity = c.Quantity,
                    subtotal = c.SubTotal
                })
            }, JsonRequestBehavior.AllowGet);
        }

        // GET: Cart
        public ActionResult Index()
        {
            var cart = GetCart();
            
            // Enrich cart items with category information from database
            var cartItemsWithCategory = new List<CartItem>();
            foreach (var item in cart)
            {
                var product = db.Product.Include(p => p.Category).FirstOrDefault(p => p.ProductID == item.ProductID);
                if (product != null)
                {
                    item.CategoryID = product.CategoryID;
                    item.CategoryName = product.Category != null ? product.Category.CategoryName : "Unknown";
                }
                cartItemsWithCategory.Add(item);
            }
            
            // Create view model
            CartViewModel viewModel = new CartViewModel
            {
                CartItems = cartItemsWithCategory
            };

            // Get related products based on cart items
            if (cart.Any())
            {
                // Get category IDs from cart items
                var cartProductIds = cart.Select(c => c.ProductID).ToList();
                var cartProducts = db.Product
                    .Include(p => p.Category)
                    .Where(p => cartProductIds.Contains(p.ProductID))
                    .ToList();

                var categoryIds = cartProducts.Select(p => p.CategoryID).Distinct().ToList();

                // Get products from same categories, excluding products already in cart
                var relatedProducts = db.Product
                    .Include(p => p.Category)
                    .Where(p => categoryIds.Contains(p.CategoryID) && !cartProductIds.Contains(p.ProductID))
                    .OrderByDescending(p => p.ProductID)
                    .Take(8) // Show up to 8 related products
                    .ToList();

                // Get related product IDs for exclusion
                var relatedProductIds = relatedProducts.Select(rp => rp.ProductID).ToList();

                // If not enough products, add best sellers
                if (relatedProducts.Count < 8)
                {
                    var productSales = db.OrderDetail
                        .GroupBy(od => od.ProductID)
                        .Select(g => new { ProductID = g.Key, TotalSold = g.Sum(od => od.Quantity) })
                        .OrderByDescending(ps => ps.TotalSold)
                        .Take(12)
                        .Select(ps => ps.ProductID)
                        .ToList();

                    if (productSales.Any())
                    {
                        // Combine exclusion lists
                        var excludedIds = cartProductIds.Concat(relatedProductIds).ToList();
                        
                        var bestSellers = db.Product
                            .Include(p => p.Category)
                            .Where(p => productSales.Contains(p.ProductID) && !excludedIds.Contains(p.ProductID))
                            .Take(8 - relatedProducts.Count)
                            .ToList();

                        relatedProducts.AddRange(bestSellers);
                        // Update excluded IDs
                        relatedProductIds.AddRange(bestSellers.Select(bs => bs.ProductID));
                    }
                }

                // If still not enough, add newest products
                if (relatedProducts.Count < 8)
                {
                    var newestProducts = db.Product
                        .Include(p => p.Category)
                        .Where(p => !cartProductIds.Contains(p.ProductID) && !relatedProductIds.Contains(p.ProductID))
                        .OrderByDescending(p => p.ProductID)
                        .Take(8 - relatedProducts.Count)
                        .ToList();

                    relatedProducts.AddRange(newestProducts);
                }

                viewModel.RelatedProducts = relatedProducts;
            }
            else
            {
                // If cart is empty, show best sellers
                var productSales = db.OrderDetail
                    .GroupBy(od => od.ProductID)
                    .Select(g => new { ProductID = g.Key, TotalSold = g.Sum(od => od.Quantity) })
                    .OrderByDescending(ps => ps.TotalSold)
                    .Take(8)
                    .Select(ps => ps.ProductID)
                    .ToList();

                if (productSales.Any())
                {
                    // Create dictionary for ordering
                    var orderDict = productSales
                        .Select((pid, index) => new { ProductID = pid, Order = index })
                        .ToDictionary(x => x.ProductID, x => x.Order);

                    // Load products into memory first
                    var bestSellers = db.Product
                        .Include(p => p.Category)
                        .Where(p => productSales.Contains(p.ProductID))
                        .ToList()
                        .OrderBy(p => orderDict.ContainsKey(p.ProductID) ? orderDict[p.ProductID] : int.MaxValue)
                        .ToList();

                    viewModel.RelatedProducts = bestSellers;
                }
                else
                {
                    // If no sales, show newest products
                    viewModel.RelatedProducts = db.Product
                        .Include(p => p.Category)
                        .OrderByDescending(p => p.ProductID)
                        .Take(8)
                        .ToList();
                }
            }

            return View(viewModel);
        }

        // POST: Cart/AddItem
        [HttpPost]
        public ActionResult AddItem(int productId, int quantity = 1)
        {
            try
            {
                if (quantity <= 0)
                {
                    quantity = 1;
                }

                var cart = GetCart();
                var product = GetProduct(productId);

                if (product == null)
                {
                    return Json(new { success = false, message = "Product not found." }, JsonRequestBehavior.AllowGet);
                }

                // Check if product already exists in cart
                var existingItem = cart.FirstOrDefault(c => c.ProductID == productId);
                if (existingItem != null)
                {
                    existingItem.Quantity += quantity;
                }
                else
                {
                    // Get category information
                    var category = db.Category.Find(product.CategoryID);
                    
                    cart.Add(new CartItem
                    {
                        ProductID = productId,
                        ProductName = product.ProductName,
                        ProductPrice = product.ProductPrice,
                        ProductImage = product.ProductImage,
                        Quantity = quantity,
                        IsSelected = true, // Default selected
                        CategoryID = product.CategoryID,
                        CategoryName = category != null ? category.CategoryName : "Unknown"
                    });
                }

                Session["Cart"] = cart;

                return Json(new 
                { 
                    success = true, 
                    message = "Product added to cart successfully!", 
                    cartCount = GetCartCount(),
                    cartTotal = GetCartTotal()
                }, JsonRequestBehavior.AllowGet);
            }
            catch (System.Exception ex)
            {
                return Json(new { success = false, message = "Error: " + ex.Message }, JsonRequestBehavior.AllowGet);
            }
        }

        // POST: Cart/RemoveItem
        [HttpPost]
        public ActionResult RemoveItem(int productId)
        {
            var cart = GetCart();
            var item = cart.FirstOrDefault(c => c.ProductID == productId);
            
            if (item != null)
            {
                cart.Remove(item);
                Session["Cart"] = cart;
            }

            return Json(new 
            { 
                success = true, 
                message = "Product removed from cart.",
                cartCount = GetCartCount(),
                cartTotal = GetCartTotal()
            });
        }

        // POST: Cart/ClearCart
        [HttpPost]
        public ActionResult ClearCart()
        {
            Session["Cart"] = new List<CartItem>();
            return Json(new { success = true, message = "Cart cleared." });
        }

        // POST: Cart/UpdateQuantity
        [HttpPost]
        public ActionResult UpdateQuantity(int productId, int quantity)
        {
            var cart = GetCart();
            var item = cart.FirstOrDefault(c => c.ProductID == productId);
            
            if (item != null)
            {
                if (quantity <= 0)
                {
                    cart.Remove(item);
                }
                else
                {
                    item.Quantity = quantity;
                }
                Session["Cart"] = cart;
            }

            return Json(new 
            { 
                success = true, 
                message = "Quantity updated.",
                cartCount = GetCartCount(),
                cartTotal = GetCartTotal(),
                itemSubtotal = item != null ? item.SubTotal : 0
            });
        }

        // POST: Cart/UpdateSelection
        [HttpPost]
        public ActionResult UpdateSelection(int productId, bool isSelected)
        {
            var cart = GetCart();
            var item = cart.FirstOrDefault(c => c.ProductID == productId);
            
            if (item != null)
            {
                item.IsSelected = isSelected;
                Session["Cart"] = cart;
            }

            return Json(new 
            { 
                success = true, 
                selectedTotal = GetSelectedTotal()
            });
        }

        // POST: Cart/Checkout
        [HttpPost]
        public ActionResult Checkout()
        {
            if (!Request.IsAuthenticated)
            {
                return Json(new { success = false, message = "Please login to checkout.", redirectUrl = Url.Action("Login", "Account") });
            }

            var cart = GetCart();
            var selectedItems = cart.Where(c => c.IsSelected).ToList();

            if (!selectedItems.Any())
            {
                return Json(new { success = false, message = "Please select at least one item to checkout." });
            }

            // Redirect to checkout page (will be implemented later)
            return Json(new { success = true, redirectUrl = Url.Action("Index", "Checkout") });
        }

        // Helper methods
        private List<CartItem> GetCart()
        {
            if (Session["Cart"] == null)
            {
                Session["Cart"] = new List<CartItem>();
            }
            return (List<CartItem>)Session["Cart"];
        }

        private int GetCartCount()
        {
            var cart = GetCart();
            return cart.Sum(c => c.Quantity);
        }

        private decimal GetCartTotal()
        {
            var cart = GetCart();
            return cart.Sum(c => c.SubTotal);
        }

        private decimal GetSelectedTotal()
        {
            var cart = GetCart();
            return cart.Where(c => c.IsSelected).Sum(c => c.SubTotal);
        }

        private Product GetProduct(int productId)
        {
            return db.Product.Find(productId);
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

