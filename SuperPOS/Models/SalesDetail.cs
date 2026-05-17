using System.ComponentModel.DataAnnotations;

namespace SuperPOS.Models
{
    public class SalesDetail
    {
        [Key]
        public int DetailID { get; set; }

        public int SaleID { get; set; }
        public virtual Sale Sale { get; set; }

        public int ItemID { get; set; }
        public virtual Item Item { get; set; }

        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal SubTotal { get; set; }
    }
}