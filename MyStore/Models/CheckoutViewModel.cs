using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace MyStore.Models
{
    public class CheckoutViewModel
    {
        [Required(ErrorMessage = "Please select a delivery method")]
        [Display(Name = "Delivery Method")]
        public string DeliveryMethod { get; set; }

        [Required(ErrorMessage = "Please select a payment method")]
        [Display(Name = "Payment Method")]
        public string PaymentMethod { get; set; }

        [Required(ErrorMessage = "Delivery address is required")]
        [Display(Name = "Delivery Address")]
        public string DeliveryAddress { get; set; }

        [Required(ErrorMessage = "Recipient name is required")]
        [Display(Name = "Recipient Name")]
        public string RecipientName { get; set; }

        [Display(Name = "Recipient Phone")]
        public string RecipientPhone { get; set; }

        public List<CartItem> CartItems { get; set; }
        public decimal SubTotal { get; set; }
        public decimal DeliveryFee { get; set; }
        public decimal TotalAmount { get; set; }
        public string DefaultAddress { get; set; }
        public string CustomerName { get; set; }
        public string CustomerPhone { get; set; }

        public CheckoutViewModel()
        {
            CartItems = new List<CartItem>();
            DeliveryMethod = "Standard";
            PaymentMethod = "Cash";
            DeliveryFee = 0;
        }
    }
}

