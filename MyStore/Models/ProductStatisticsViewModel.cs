using System.Collections.Generic;

namespace MyStore.Models
{
    public class ProductStatisticsViewModel
    {
        public List<CategoryStatistics> CategoryStatistics { get; set; }
        public int TotalProducts { get; set; }

        public ProductStatisticsViewModel()
        {
            CategoryStatistics = new List<CategoryStatistics>();
        }
    }

    public class CategoryStatistics
    {
        public int CategoryID { get; set; }
        public string CategoryName { get; set; }
        public int Quantity { get; set; }
        public decimal? HighestPrice { get; set; }
        public decimal? LowestPrice { get; set; }
        public decimal? AveragePrice { get; set; }
    }
}

