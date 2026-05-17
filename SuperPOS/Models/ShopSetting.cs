using System.ComponentModel.DataAnnotations;

namespace SuperPOS.Models
{
    public class ShopSetting
    {
        [Key]
        public int ID { get; set; }
        public string ShopName { get; set; }
        public string Address { get; set; }
        public string PhoneNumber { get; set; }
        public string GreetingMessage { get; set; }

        public string? DefaultPrinterName { get; set; } 
        public string? BarcodePrinterName { get; set; } 
        public int PaperSizeMM { get; set; }
    }
}