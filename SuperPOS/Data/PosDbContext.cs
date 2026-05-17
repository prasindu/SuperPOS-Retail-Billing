using Microsoft.EntityFrameworkCore;
using SuperPOS.Models;
using System.IO; 

namespace SuperPOS.Data
{
    public class PosDbContext : DbContext
    {
        // Database Tables
        public DbSet<User> Users { get; set; }
        public DbSet<Item> Items { get; set; }
        public DbSet<ShopSetting> ShopSettings { get; set; }
        public DbSet<Sale> Sales { get; set; }
        public DbSet<SalesDetail> SalesDetails { get; set; }
        public DbSet<ShiftSession> ShiftSessions { get; set; }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            // 🔴 1. Default Server එක විදිහට LocalDB එක තියාගන්නවා
            string serverName = "(localdb)\\mssqllocaldb";
            string configFilePath = "server_config.txt";

            // 🔴 2. ෆයිල් එක තියෙනවා නම් ඒකෙන් IP එක කියවනවා
            if (File.Exists(configFilePath))
            {
                string savedIP = File.ReadAllText(configFilePath).Trim();
                if (!string.IsNullOrEmpty(savedIP))
                {
                    serverName = savedIP;
                }
            }

            // 🔴 3. අදාළ IP එක දාලා Connection String එක හදනවා
            // (ඔබ Network එකක SQL Server Authentication පාවිච්චි කරනවා නම් මෙතනට 'User Id=sa;Password=yourpassword;' එකතු කරන්න පුළුවන්)
            string connString = $"Server={serverName};Database=SuperPosDB;Trusted_Connection=True;TrustServerCertificate=True;";

            optionsBuilder.UseSqlServer(connString);
        }

        protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
        {
            configurationBuilder.Properties<decimal>().HavePrecision(18, 2);
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<User>().HasData(
                new User { UserID = 1, Username = "admin", PasswordHash = "admin123", Role = "Admin", PinNumber = "1234" }
            );

            modelBuilder.Entity<ShopSetting>().HasData(
                new ShopSetting { ID = 1, ShopName = "My Super POS", Address = "Colombo, Sri Lanka", PhoneNumber = "0112345678", GreetingMessage = "Thank You! Come Again." }
            );
        }
    }
}