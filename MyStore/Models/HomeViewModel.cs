using System.Collections.Generic;
using System.Web.Mvc;

namespace MyStore.Models
{
    public class HomeViewModel
    {
        // Search
        public string SearchTerm { get; set; }

        // Featured Products (Top 10 most sold)
        public List<Product> FeaturedProducts { get; set; }

        // Product List (20 least sold, paginated)
        public List<Product> Products { get; set; }

        // Pagination
        public int Page { get; set; }
        public int PageSize { get; set; }
        public int TotalCount { get; set; }
        public int TotalPages { get; set; }

        // Categories for search dropdown
        public SelectList Categories { get; set; }

        // Sort and Filter
        public string SortBy { get; set; } // "price", "name", "newest", "oldest"
        public string SortOrder { get; set; } // "asc", "desc"
        public decimal? MinPrice { get; set; }
        public decimal? MaxPrice { get; set; }

        public HomeViewModel()
        {
            FeaturedProducts = new List<Product>();
            Products = new List<Product>();
            Page = 1;
            PageSize = 6;
            SortBy = "newest";
            SortOrder = "desc";
        }
    }
}

