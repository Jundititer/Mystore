using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;
using MyStore.Models;

namespace MyStore.Controllers
{
    [Authorize]
    public class CheckoutController : Controller
    {
        private MyStoreEntities db = new MyStoreEntities();

        // GET: Checkout
        public ActionResult Index()
        {
            // Check if user is logged in
            string username = Session["Username"] as string;
            if (string.IsNullOrEmpty(username))
            {
                return RedirectToAction("Login", "Account", new { returnUrl = Url.Action("Index", "Checkout") });
            }

            // Get cart from session
            var cart = GetCart();
            var selectedItems = cart.Where(c => c.IsSelected).ToList();

            if (!selectedItems.Any())
            {
                TempData["ErrorMessage"] = "Your cart is empty. Please add items to cart before checkout.";
                return RedirectToAction("Index", "Cart");
            }

            // Get customer information
            var customer = db.Customer.FirstOrDefault(c => c.Username == username);
            if (customer == null)
            {
                return RedirectToAction("Login", "Account");
            }

            // Calculate totals
            decimal subTotal = selectedItems.Sum(c => c.SubTotal);
            decimal deliveryFee = CalculateDeliveryFee("Standard"); // Default to Standard
            decimal totalAmount = subTotal + deliveryFee;

            // Create view model
            CheckoutViewModel viewModel = new CheckoutViewModel
            {
                CartItems = selectedItems,
                SubTotal = subTotal,
                DeliveryFee = deliveryFee,
                TotalAmount = totalAmount,
                DefaultAddress = customer.CustomerAddress ?? "",
                DeliveryAddress = customer.CustomerAddress ?? "",
                DeliveryMethod = "Standard",
                PaymentMethod = "Cash",
                CustomerName = customer.CustomerName ?? "",
                CustomerPhone = customer.CustomerPhone ?? "",
                RecipientName = customer.CustomerName ?? "",
                RecipientPhone = customer.CustomerPhone ?? ""
            };

            return View(viewModel);
        }

        // POST: Checkout
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Index(CheckoutViewModel model)
        {
            // Check if user is logged in
            string username = Session["Username"] as string;
            if (string.IsNullOrEmpty(username))
            {
                return RedirectToAction("Login", "Account");
            }

            // Get customer
            var customer = db.Customer.FirstOrDefault(c => c.Username == username);
            if (customer == null)
            {
                return RedirectToAction("Login", "Account");
            }

            // Get cart from session
            var cart = GetCart();
            var selectedItems = cart.Where(c => c.IsSelected).ToList();

            if (!selectedItems.Any())
            {
                ModelState.AddModelError("", "Your cart is empty. Please add items to cart before checkout.");
                model.CartItems = new List<CartItem>();
                model.SubTotal = 0;
                model.DeliveryFee = 0;
                model.TotalAmount = 0;
                model.CustomerName = customer.CustomerName ?? "";
                model.CustomerPhone = customer.CustomerPhone ?? "";
                if (string.IsNullOrEmpty(model.RecipientName))
                {
                    model.RecipientName = customer.CustomerName ?? "";
                }
                if (string.IsNullOrEmpty(model.RecipientPhone))
                {
                    model.RecipientPhone = customer.CustomerPhone ?? "";
                }
                return View(model);
            }

            // Validate required fields
            if (string.IsNullOrWhiteSpace(model.RecipientName))
            {
                ModelState.AddModelError("RecipientName", "Recipient name is required.");
            }

            if (string.IsNullOrWhiteSpace(model.DeliveryAddress))
            {
                ModelState.AddModelError("DeliveryAddress", "Delivery address is required.");
            }

            // Validate model
            if (ModelState.IsValid)
            {
                try
                {
                    // Calculate totals
                    decimal subTotal = selectedItems.Sum(c => c.SubTotal);
                    decimal deliveryFee = CalculateDeliveryFee(model.DeliveryMethod);
                    decimal totalAmount = subTotal + deliveryFee;

                    // Format delivery address with recipient info
                    string fullDeliveryAddress = model.DeliveryAddress;
                    if (!string.IsNullOrWhiteSpace(model.RecipientName) || !string.IsNullOrWhiteSpace(model.RecipientPhone))
                    {
                        var addressParts = new List<string>();
                        if (!string.IsNullOrWhiteSpace(model.RecipientName))
                        {
                            addressParts.Add("Người nhận: " + model.RecipientName);
                        }
                        if (!string.IsNullOrWhiteSpace(model.RecipientPhone))
                        {
                            addressParts.Add("SĐT: " + model.RecipientPhone);
                        }
                        addressParts.Add("Địa chỉ: " + model.DeliveryAddress);
                        fullDeliveryAddress = string.Join("\n", addressParts);
                    }

                    // Create order
                    Order order = new Order
                    {
                        CustomerID = customer.CustomerID,
                        OrderDate = DateTime.Now,
                        TotalAmount = totalAmount,
                        PaymentStatus = model.PaymentMethod,
                        AddressDelivery = fullDeliveryAddress
                    };

                    db.Order.Add(order);
                    db.SaveChanges(); // Save to get OrderID

                    // Create order details
                    foreach (var item in selectedItems)
                    {
                        OrderDetail orderDetail = new OrderDetail
                        {
                            OrderID = order.OrderID,
                            ProductID = item.ProductID,
                            Quantity = item.Quantity,
                            UnitPrice = item.ProductPrice
                        };

                        db.OrderDetail.Add(orderDetail);
                    }

                    db.SaveChanges();

                    // Note: We do NOT update customer profile - the recipient info is only for this order

                    // Remove ordered items from cart
                    foreach (var item in selectedItems)
                    {
                        cart.Remove(item);
                    }
                    Session["Cart"] = cart;

                    // Redirect to success page
                    return RedirectToAction("Success", new { orderId = order.OrderID });
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", "Error creating order: " + ex.Message);
                }
            }

            // If model is invalid, recalculate totals and return view
            decimal recalcSubTotal = selectedItems.Sum(c => c.SubTotal);
            decimal recalcDeliveryFee = CalculateDeliveryFee(model.DeliveryMethod);
            decimal recalcTotalAmount = recalcSubTotal + recalcDeliveryFee;

            model.CartItems = selectedItems;
            model.SubTotal = recalcSubTotal;
            model.DeliveryFee = recalcDeliveryFee;
            model.TotalAmount = recalcTotalAmount;
            model.DefaultAddress = customer.CustomerAddress ?? "";
            model.CustomerName = customer.CustomerName ?? "";
            model.CustomerPhone = customer.CustomerPhone ?? "";

            return View(model);
        }

        // GET: Checkout/Success
        public ActionResult Success(int orderId)
        {
            string username = Session["Username"] as string;
            if (string.IsNullOrEmpty(username))
            {
                return RedirectToAction("Login", "Account");
            }

            var customer = db.Customer.FirstOrDefault(c => c.Username == username);
            if (customer == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var order = db.Order.Include("OrderDetail").FirstOrDefault(o => o.OrderID == orderId && o.CustomerID == customer.CustomerID);
            if (order == null)
            {
                return HttpNotFound();
            }

            return View(order);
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

        private decimal CalculateDeliveryFee(string deliveryMethod)
        {
            // Calculate delivery fee based on method
            switch (deliveryMethod)
            {
                case "Express":
                    return 50000; // 50,000 VND
                case "Standard":
                    return 30000; // 30,000 VND
                case "Economy":
                    return 20000; // 20,000 VND
                default:
                    return 30000;
            }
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

