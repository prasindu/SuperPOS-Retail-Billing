using System;
using System.IO;
using Microsoft.EntityFrameworkCore;
using SuperPOS.Data;

namespace SuperPOS.Utils // ඔබේ namespace එක යොදන්න
{
    public static class BackupManager
    {
        public static string PerformBackup()
        {
            try
            {
                // 1. Backup සේව් වෙන ෆෝල්ඩර් එක (D: Drive එකේ)
                string backupFolder = @"D:\SuperPOS_Backups";

                if (!Directory.Exists(backupFolder))
                {
                    Directory.CreateDirectory(backupFolder);
                }

                // 2. ෆයිල් එකේ නම (දිනය සහ වෙලාව එක්ක)
                string fileName = $"POS_Backup_{DateTime.Now:yyyyMMdd_HHmmss}.bak";
                string fullPath = Path.Combine(backupFolder, fileName);

                // 3. Database එකට Connect වෙලා Backup Query එක Run කිරීම
                using (var db = new PosDbContext())
                {
                    // Database එකේ ඇත්ත නම ගන්නවා
                    string dbName = db.Database.GetDbConnection().Database;

                    string query = $"BACKUP DATABASE [{dbName}] TO DISK = '{fullPath}'";
                    db.Database.ExecuteSqlRaw(query);
                }

                return fullPath; // සාර්ථක නම් ෆයිල් එක තියෙන තැන එවනවා
            }
            catch (Exception ex)
            {
                throw new Exception("Backup Failed: " + ex.Message);
            }
        }
    }
}