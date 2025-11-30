using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;
using MyStore.Models;

namespace MyStore.Controllers
{
    [Authorize]
    public class OrdersController : Controller
    {
        private MyStoreEntities db = new MyStoreEntities();

        // GET: Orders/MyOrder
        public ActionResult MyOrder(string searchTerm = "", string statusFilter = "All")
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

            // Get all orders for this customer
            IQueryable<Order> ordersQuery = db.Order
                .Include(o => o.OrderDetail)
                .Include(o => o.OrderDetail.Select(od => od.Product))
                .Where(o => o.CustomerID == customer.CustomerID);

            // Apply search filter
            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                int orderId;
                bool isOrderId = int.TryParse(searchTerm, out orderId);

                if (isOrderId)
                {
                    // Search by Order ID
                    ordersQuery = ordersQuery.Where(o => o.OrderID == orderId);
                }
                else
                {
                    // Search by product name
                    ordersQuery = ordersQuery.Where(o => o.OrderDetail.Any(od => 
                        od.Product.ProductName.Contains(searchTerm) || 
                        od.Product.ProductDescription.Contains(searchTerm)));
                }
            }

            // Order and materialize
            var orders = ordersQuery
                .OrderByDescending(o => o.OrderDate)
                .ToList();

            // Group orders by status
            var orderGroups = new List<OrderGroup>();

            // Determine order status (for now, we'll use a simple logic based on PaymentStatus and OrderDate)
            // In a real application, you would have an OrderStatus field
            var allOrders = orders.Select(o => new OrderWithDetails
            {
                Order = o,
                OrderDetails = o.OrderDetail.Select(od => new OrderDetailWithProduct
                {
                    OrderDetail = od,
                    Product = od.Product
                }).ToList(),
                OrderStatus = GetOrderStatus(o) // Helper method to determine status
            }).ToList();

            // Filter by status if not "All"
            if (statusFilter != "All")
            {
                allOrders = allOrders.Where(o => o.OrderStatus == statusFilter).ToList();
            }

            // Group by status
            var statusGroups = allOrders.GroupBy(o => o.OrderStatus).ToList();

            foreach (var group in statusGroups)
            {
                var orderGroup = new OrderGroup
                {
                    Status = group.Key,
                    StatusDisplay = GetStatusDisplay(group.Key),
                    Orders = group.ToList()
                };
                orderGroups.Add(orderGroup);
            }

            // If "All" tab, show all groups
            // If specific status tab, show only that group
            if (statusFilter != "All")
            {
                orderGroups = orderGroups.Where(g => g.Status == statusFilter).ToList();
            }

            var viewModel = new MyOrderViewModel
            {
                SearchTerm = searchTerm,
                StatusFilter = statusFilter,
                OrderGroups = orderGroups
            };

            return View(viewModel);
        }

        // GET: Orders/Details
        public ActionResult Details(int id)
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

            var order = db.Order
                .Include(o => o.OrderDetail)
                .Include(o => o.OrderDetail.Select(od => od.Product))
                .FirstOrDefault(o => o.OrderID == id && o.CustomerID == customer.CustomerID);

            if (order == null)
            {
                return HttpNotFound();
            }

            return View(order);
        }

        // POST: Orders/Reorder
        [HttpPost]
        public ActionResult Reorder(int orderId)
        {
            string username = Session["Username"] as string;
            if (string.IsNullOrEmpty(username))
            {
                return Json(new { success = false, message = "Please login first." });
            }

            var customer = db.Customer.FirstOrDefault(c => c.Username == username);
            if (customer == null)
            {
                return Json(new { success = false, message = "Customer not found." });
            }

            var order = db.Order
                .Include(o => o.OrderDetail)
                .Include(o => o.OrderDetail.Select(od => od.Product))
                .FirstOrDefault(o => o.OrderID == orderId && o.CustomerID == customer.CustomerID);

            if (order == null)
            {
                return Json(new { success = false, message = "Order not found." });
            }

            try
            {
                // Get cart from session
                var cart = GetCart();

                // Add all products from order to cart
                foreach (var orderDetail in order.OrderDetail)
                {
                    var existingItem = cart.FirstOrDefault(c => c.ProductID == orderDetail.ProductID);
                    if (existingItem != null)
                    {
                        existingItem.Quantity += orderDetail.Quantity;
                    }
                    else
                    {
                        var product = orderDetail.Product;
                        var category = db.Category.Find(product.CategoryID);
                        
                        cart.Add(new CartItem
                        {
                            ProductID = product.ProductID,
                            ProductName = product.ProductName,
                            ProductPrice = orderDetail.UnitPrice, // Use the price from order
                            ProductImage = product.ProductImage,
                            Quantity = orderDetail.Quantity,
                            IsSelected = true,
                            CategoryID = product.CategoryID,
                            CategoryName = category != null ? category.CategoryName : "Unknown"
                        });
                    }
                }

                Session["Cart"] = cart;

                return Json(new { success = true, message = "Products added to cart successfully!", cartCount = cart.Sum(c => c.Quantity) });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Error: " + ex.Message });
            }
        }

        // Helper methods
        private string GetOrderStatus(Order order)
        {
            // Simple status logic - in production, you should have an OrderStatus field
            // For now, we'll use a time-based logic or PaymentStatus
            // This is a placeholder - you should add OrderStatus to your Order model
            
            // If PaymentStatus is null or empty, it's pending payment
            if (string.IsNullOrEmpty(order.PaymentStatus))
            {
                return "Pending";
            }

            // Check if order is cancelled (you might have a Cancelled flag)
            // For now, we'll use a simple date-based logic
            var daysSinceOrder = (DateTime.Now - order.OrderDate).Days;

            if (daysSinceOrder < 1)
            {
                return "Pending"; // Chờ thanh toán
            }
            else if (daysSinceOrder < 3)
            {
                return "Processing"; // Đang xử lý
            }
            else if (daysSinceOrder < 7)
            {
                return "Shipping"; // Đang vận chuyển
            }
            else
            {
                return "Delivered"; // Đã giao
            }
        }

        private string GetStatusDisplay(string status)
        {
            switch (status)
            {
                case "Pending":
                    return "Pending Payment";
                case "Processing":
                    return "Processing";
                case "Shipping":
                    return "Shipping";
                case "Delivered":
                    return "Delivered";
                case "Cancelled":
                    return "Cancelled";
                default:
                    return status;
            }
        }

        private List<CartItem> GetCart()
        {
            if (Session["Cart"] == null)
            {
                Session["Cart"] = new List<CartItem>();
            }
            return (List<CartItem>)Session["Cart"];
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

