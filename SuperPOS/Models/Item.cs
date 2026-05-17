using System.ComponentModel.DataAnnotations;

namespace SuperPOS.Models
{
    public class Item
    {
        [Key]
        public int ItemID { get; set; }
        public string Barcode { get; set; }
        public string ItemName { get; set; }
        public decimal CostPrice { get; set; }
        public decimal SalePrice { get; set; }
        public int Quantity { get; set; }
        public int MinStockLevel { get; set; } 
    }
}