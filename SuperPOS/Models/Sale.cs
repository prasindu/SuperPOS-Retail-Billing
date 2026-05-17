using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace SuperPOS.Models
{
    public class Sale
    {
        [Key]
        public int SaleID { get; set; }
        public string BillNumber { get; set; }
        public DateTime SaleDate { get; set; } = DateTime.Now;
        public decimal TotalAmount { get; set; }
        public decimal DiscountAmount { get; set; }
        public decimal NetAmount { get; set; }
        public string PaymentMode { get; set; } 

        public int CashierID { get; set; }
        public virtual User Cashier { get; set; } 

        public virtual ICollection<SalesDetail> SalesDetails { get; set; }
    }
}