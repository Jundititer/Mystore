using System.Collections.Generic;

namespace MyStore.Models
{
    public class MyOrderViewModel
    {
        public string SearchTerm { get; set; }
        public string StatusFilter { get; set; } // "All", "Pending", "Processing", "Shipping", "Delivered", "Cancelled"
        public List<OrderGroup> OrderGroups { get; set; }

        public MyOrderViewModel()
        {
            OrderGroups = new List<OrderGroup>();
            StatusFilter = "All";
        }
    }

    public class OrderGroup
    {
        public string Status { get; set; }
        public string StatusDisplay { get; set; }
        public List<OrderWithDetails> Orders { get; set; }

        public OrderGroup()
        {
            Orders = new List<OrderWithDetails>();
        }
    }

    public class OrderWithDetails
    {
        public Order Order { get; set; }
        public List<OrderDetailWithProduct> OrderDetails { get; set; }
        public string OrderStatus { get; set; } // Calculated status

        public OrderWithDetails()
        {
            OrderDetails = new List<OrderDetailWithProduct>();
        }
    }

    public class OrderDetailWithProduct
    {
        public OrderDetail OrderDetail { get; set; }
        public Product Product { get; set; }
    }
}

