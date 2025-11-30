using System.Collections.Generic;

namespace MyStore.Models
{
    public class CartViewModel
    {
        public List<CartItem> CartItems { get; set; }
        public List<Product> RelatedProducts { get; set; }

        public CartViewModel()
        {
            CartItems = new List<CartItem>();
            RelatedProducts = new List<Product>();
        }
    }
}

