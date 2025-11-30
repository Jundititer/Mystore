using System.Collections.Generic;
using System.Web.Mvc;

namespace MyStore.Models
{
    public class ProductSearchViewModel
    {
        // Search criteria
        public string SearchName { get; set; }
        public int? CategoryID { get; set; }
        public decimal? MinPrice { get; set; }
        public decimal? MaxPrice { get; set; }

        // Sort criteria
        public string SortBy { get; set; }
        public string SortOrder { get; set; }

        // Pagination
        public int Page { get; set; }
        public int PageSize { get; set; }
        public int TotalCount { get; set; }
        public int TotalPages { get; set; }

        // Results
        public IEnumerable<Product> Products { get; set; }

        // Dropdown lists
        public SelectList Categories { get; set; }
        public SelectList SortOptions { get; set; }

        public ProductSearchViewModel()
        {
            Page = 1;
            PageSize = 10;
            SortBy = "ProductName";
            SortOrder = "ASC";
            Products = new List<Product>();
        }
    }
}

