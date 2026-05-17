using System.ComponentModel.DataAnnotations;

namespace SuperPOS.Models
{
    public class User
    {
        [Key]
        public int UserID { get; set; }
        public string Username { get; set; }
        public string PasswordHash { get; set; }
        public string Role { get; set; } 
        public string PinNumber { get; set; } 
    }
}