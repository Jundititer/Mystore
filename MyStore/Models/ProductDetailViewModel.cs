using System.Collections.Generic;

namespace MyStore.Models
{
    public class ProductDetailViewModel
    {
        public Product Product { get; set; }
        public int TotalSold { get; set; }
        public List<Product> RelatedProducts { get; set; }
        
        // Top Deals
        public List<Product> TopDeals { get; set; }
        public int TopDealsPage { get; set; }
        public int TopDealsPageSize { get; set; }
        public int TopDealsTotalCount { get; set; }
        public int TopDealsTotalPages { get; set; }

        public ProductDetailViewModel()
        {
            RelatedProducts = new List<Product>();
            TopDeals = new List<Product>();
            TopDealsPage = 1;
            TopDealsPageSize = 3;
        }
    }
}

