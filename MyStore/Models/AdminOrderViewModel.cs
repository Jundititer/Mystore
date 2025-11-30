using System;
using System.Collections.Generic;
using System.Web.Mvc;

namespace MyStore.Models
{
    public class OrderWithStatus
    {
        public Order Order { get; set; }
        public string OrderStatus { get; set; }
    }

    public class AdminOrderViewModel
    {
        public string SearchTerm { get; set; }
        public string StatusFilter { get; set; }
        public int Page { get; set; }
        public int PageSize { get; set; }
        public int TotalCount { get; set; }
        public int TotalPages { get; set; }
        public List<OrderWithStatus> Orders { get; set; }
        public List<SelectListItem> StatusOptions { get; set; }

        public AdminOrderViewModel()
        {
            Page = 1;
            PageSize = 10;
            StatusFilter = "All";
            Orders = new List<OrderWithStatus>();
            StatusOptions = new List<SelectListItem>();
        }
    }
}

