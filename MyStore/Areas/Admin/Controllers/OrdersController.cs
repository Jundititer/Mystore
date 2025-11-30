using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;
using MyStore.Models;
using MyStore.Areas.Admin.Filters;

namespace MyStore.Areas.Admin.Controllers
{
    [AdminAuthorize]
    public class OrdersController : Controller
    {
        private MyStoreEntities db = new MyStoreEntities();

        // GET: Admin/Orders
        public ActionResult Index(string searchTerm = "", string statusFilter = "All", int page = 1)
        {
            var viewModel = new AdminOrderViewModel
            {
                SearchTerm = searchTerm,
                StatusFilter = statusFilter,
                Page = page,
                PageSize = 10
            };

            // Get all orders with related data
            IQueryable<Order> ordersQuery = db.Order
                .Include(o => o.Customer)
                .Include(o => o.OrderDetail)
                .Include(o => o.OrderDetail.Select(od => od.Product));

            // Apply search filter
            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                int orderId;
                bool isOrderId = int.TryParse(searchTerm.Trim(), out orderId);

                if (isOrderId)
                {
                    // Search by Order ID
                    ordersQuery = ordersQuery.Where(o => o.OrderID == orderId);
                }
                else
                {
                    // Search by customer name or product name
                    ordersQuery = ordersQuery.Where(o =>
                        o.Customer.CustomerName.Contains(searchTerm) ||
                        o.Customer.Username.Contains(searchTerm) ||
                        o.OrderDetail.Any(od => od.Product.ProductName.Contains(searchTerm))
                    );
                }
            }

            // Determine order status and apply filter
            var ordersList = ordersQuery.ToList();
            var ordersWithStatus = ordersList.Select(o => new
            {
                Order = o,
                OrderStatus = GetOrderStatus(o)
            }).ToList();

            // Apply status filter
            if (statusFilter != "All")
            {
                ordersWithStatus = ordersWithStatus.Where(o => o.OrderStatus == statusFilter).ToList();
            }

            // Get total count
            viewModel.TotalCount = ordersWithStatus.Count;
            viewModel.TotalPages = (int)Math.Ceiling((double)viewModel.TotalCount / viewModel.PageSize);

            // Apply pagination
            var pagedOrders = ordersWithStatus
                .OrderByDescending(o => o.Order.OrderDate)
                .Skip((viewModel.Page - 1) * viewModel.PageSize)
                .Take(viewModel.PageSize)
                .ToList();

            // Convert to OrderWithStatus list
            viewModel.Orders = pagedOrders.Select(o => new OrderWithStatus
            {
                Order = o.Order,
                OrderStatus = o.OrderStatus
            }).ToList();

            // Populate status filter options
            viewModel.StatusOptions = new List<SelectListItem>
            {
                new SelectListItem { Value = "All", Text = "All Orders", Selected = statusFilter == "All" },
                new SelectListItem { Value = "Pending", Text = "Pending Payment", Selected = statusFilter == "Pending" },
                new SelectListItem { Value = "Processing", Text = "Processing", Selected = statusFilter == "Processing" },
                new SelectListItem { Value = "Shipping", Text = "Shipping", Selected = statusFilter == "Shipping" },
                new SelectListItem { Value = "Delivered", Text = "Delivered", Selected = statusFilter == "Delivered" },
                new SelectListItem { Value = "Cancelled", Text = "Cancelled", Selected = statusFilter == "Cancelled" }
            };

            return View(viewModel);
        }

        // GET: Admin/Orders/Details/5
        public ActionResult Details(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(System.Net.HttpStatusCode.BadRequest);
            }

            Order order = db.Order
                .Include(o => o.Customer)
                .Include(o => o.OrderDetail)
                .Include(o => o.OrderDetail.Select(od => od.Product))
                .Include(o => o.OrderDetail.Select(od => od.Product.Category))
                .FirstOrDefault(o => o.OrderID == id);

            if (order == null)
            {
                return HttpNotFound();
            }

            // Create OrderWithStatus view model
            var orderWithStatus = new OrderWithStatus
            {
                Order = order,
                OrderStatus = GetOrderStatus(order)
            };

            return View(orderWithStatus);
        }

        // POST: Admin/Orders/UpdateStatus
        [HttpPost]
        public ActionResult UpdateStatus(int orderId, string status)
        {
            try
            {
                var order = db.Order.Find(orderId);
                if (order == null)
                {
                    return Json(new { success = false, message = "Order not found" });
                }

                // Update payment status based on the new status
                switch (status)
                {
                    case "Pending":
                        order.PaymentStatus = "Pending";
                        break;
                    case "Processing":
                        order.PaymentStatus = "Processing";
                        break;
                    case "Shipping":
                        order.PaymentStatus = "Shipping";
                        break;
                    case "Delivered":
                        order.PaymentStatus = "Delivered";
                        break;
                    case "Cancelled":
                        order.PaymentStatus = "Cancelled";
                        break;
                }

                db.SaveChanges();

                return Json(new { success = true, message = "Order status updated successfully" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Error updating order status: " + ex.Message });
            }
        }

        // Helper method to determine order status
        private string GetOrderStatus(Order order)
        {
            if (!string.IsNullOrEmpty(order.PaymentStatus))
            {
                return order.PaymentStatus;
            }

            // Default status based on order date (simple logic)
            var daysSinceOrder = (DateTime.Now - order.OrderDate).Days;

            if (daysSinceOrder < 1)
            {
                return "Pending";
            }
            else if (daysSinceOrder < 3)
            {
                return "Processing";
            }
            else if (daysSinceOrder < 7)
            {
                return "Shipping";
            }
            else
            {
                return "Delivered";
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

