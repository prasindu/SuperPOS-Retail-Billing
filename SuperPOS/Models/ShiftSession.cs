using System;
using System.ComponentModel.DataAnnotations;

namespace SuperPOS.Models
{
    public class ShiftSession
    {
        [Key]
        public int SessionID { get; set; }
        public int UserID { get; set; }
        public DateTime StartTime { get; set; } = DateTime.Now;
        public DateTime? EndTime { get; set; }
        public decimal FloatAmount { get; set; } 
        public decimal ActualAmount { get; set; } 
        public string Status { get; set; } 
    }
}