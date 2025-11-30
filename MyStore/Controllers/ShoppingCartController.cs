using System.Collections.Generic;
using System.Linq;
using System.Web.Mvc;
using MyStore.Models;

namespace MyStore.Controllers
{
    public class ShoppingCartController : Controller
    {
        // GET: ShoppingCart
        public ActionResult Index()
        {
            var cart = GetCart();
            return View(cart);
        }

        // POST: ShoppingCart/AddToCart
        [HttpPost]
        public ActionResult AddToCart(int productId, int quantity)
        {
            var cart = GetCart();
            var product = GetProduct(productId);

            if (product == null)
            {
                return Json(new { success = false, message = "Product not found." });
            }

            // Check if product already exists in cart
            var existingItem = cart.FirstOrDefault(c => c.ProductID == productId);
            if (existingItem != null)
            {
                existingItem.Quantity += quantity;
            }
            else
            {
                cart.Add(new CartItem
                {
                    ProductID = productId,
                    ProductName = product.ProductName,
                    ProductPrice = product.ProductPrice,
                    ProductImage = product.ProductImage,
                    Quantity = quantity
                });
            }

            Session["Cart"] = cart;

            return Json(new { success = true, message = "Product added to cart.", cartCount = GetCartCount() });
        }

        // POST: ShoppingCart/RemoveFromCart
        [HttpPost]
        public ActionResult RemoveFromCart(int productId)
        {
            var cart = GetCart();
            var item = cart.FirstOrDefault(c => c.ProductID == productId);
            
            if (item != null)
            {
                cart.Remove(item);
                Session["Cart"] = cart;
            }

            return Json(new { success = true, cartCount = GetCartCount() });
        }

        // POST: ShoppingCart/UpdateQuantity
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

            return Json(new { success = true, cartCount = GetCartCount() });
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

        private Product GetProduct(int productId)
        {
            using (var db = new MyStoreEntities())
            {
                return db.Product.Find(productId);
            }
        }
    }
}

