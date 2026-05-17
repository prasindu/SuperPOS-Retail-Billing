using System;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using SuperPOS.Data;
using SuperPOS.Models;
using SuperPOS.Utils; // 🔴 Auto Backup එකට අදාළ BackupManager එක තියෙන්නේ මෙතනයි

namespace SuperPOS.Views
{
    public partial class EndShiftWindow : Window
    {
        private PosDbContext db = new PosDbContext();
        private decimal expectedCash = 0;

        public EndShiftWindow()
        {
            InitializeComponent();
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            if (AppState.CurrentSession == null)
            {
                MessageBox.Show("No active shift found!", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                this.Close();
                return;
            }

            // 1. උදේ දාපු ගාණ
            decimal floatAmt = AppState.CurrentSession.FloatAmount;
            txtFloat.Text = $"Rs. {floatAmt:F2}";

            // 2. මේ Shift එක ඇතුළේ ගහපු 'Cash' බිල් වල මුළු ගාණ (Card/Naya නැතුව)
            var cashSales = db.Sales
                .Where(s => s.CashierID == AppState.CurrentUser.UserID
                         && s.SaleDate >= AppState.CurrentSession.StartTime
                         && s.PaymentMode == "Cash")
                .Sum(s => (decimal?)s.NetAmount) ?? 0;

            txtCashSales.Text = $"Rs. {cashSales:F2}";

            // 3. ලාච්චුවේ තියෙන්න ඕනේ මුළු ගාණ
            expectedCash = floatAmt + cashSales;
            txtExpectedCash.Text = $"Rs. {expectedCash:F2}";

            txtActualCash.Focus();
        }

        // Cashier සල්ලි ගණන් කරලා ගහද්දි වෙනස (Difference) පෙන්නනවා
        private void txtActualCash_TextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
        {
            if (decimal.TryParse(txtActualCash.Text, out decimal actualCash))
            {
                decimal difference = actualCash - expectedCash;

                lblDifference.Text = $"Difference: Rs. {difference:F2}";

                if (difference < 0)
                    lblDifference.Foreground = Brushes.Red; // සල්ලි අඩු නම් රතු පාටින්
                else if (difference > 0)
                    lblDifference.Foreground = Brushes.Orange; // වැඩි නම් තැඹිලි පාටින්
                else
                    lblDifference.Foreground = Brushes.Green; // ගාණ හරියටම හරි නම් කොළ පාටින්
            }
        }

        private void BtnCloseShift_Click(object sender, RoutedEventArgs e)
        {
            if (decimal.TryParse(txtActualCash.Text, out decimal actualCash))
            {
                // Database එකේ අදාළ Shift එක Update කරනවා
                var session = db.ShiftSessions.Find(AppState.CurrentSession.SessionID);
                if (session != null)
                {
                    session.EndTime = DateTime.Now;
                    session.ActualAmount = actualCash;
                    session.Status = "Closed";

                    db.SaveChanges();
                }

                // 🔴 අලුතින් එකතු කළ Auto Backup කොටස (Shift එක ඉවර වෙද්දී)
                try
                {
                    string backupPath = BackupManager.PerformBackup();
                    MessageBox.Show($"Shift Closed Successfully!\nAuto Backup Created at: {backupPath}\n\nSystem will now logout.", "Shift Ended", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    // Backup එකේ අවුලක් ආවත් Shift එක Close වෙන එක නවතින්නේ නැති වෙන්න මෙහෙම දානවා
                    MessageBox.Show("Shift closed, but Auto Backup failed!\nError: " + ex.Message, "Backup Warning", MessageBoxButton.OK, MessageBoxImage.Warning);
                }

                // Global State එක Clear කරනවා
                AppState.CurrentSession = null;
                AppState.CurrentUser = null;

                // ආයෙත් Login එකට යනවා
                LoginWindow loginWin = new LoginWindow();
                loginWin.Show();

                // දැනට ඕපන් වෙලා තියෙන Sales Window එකයි මේ Window එකයි වහනවා
                foreach (Window win in Application.Current.Windows)
                {
                    if (win is SalesWindow) win.Close();
                }
                this.Close();
            }
            else
            {
                MessageBox.Show("Please enter the actual cash amount!", "Warning", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
    }
}