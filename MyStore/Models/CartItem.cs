namespace MyStore.Models
{
    public class CartItem
    {
        public int ProductID { get; set; }
        public string ProductName { get; set; }
        public decimal ProductPrice { get; set; }
        public string ProductImage { get; set; }
        public int Quantity { get; set; }
        public bool IsSelected { get; set; }
        public int CategoryID { get; set; }
        public string CategoryName { get; set; }
        public decimal SubTotal
        {
            get { return ProductPrice * Quantity; }
        }
    }
}

