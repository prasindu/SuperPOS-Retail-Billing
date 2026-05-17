using System;
using System.Linq;
using System.Windows;
using SuperPOS.Data;
using SuperPOS.Models;

namespace SuperPOS.Views
{
    public partial class LoginWindow : Window
    {
        private PosDbContext db = new PosDbContext();

        public LoginWindow()
        {
            InitializeComponent();
        }

        private void BtnLogin_Click(object sender, RoutedEventArgs e)
        {
            string user = txtUsername.Text;
            string pass = txtPassword.Password;

            var dbUser = db.Users.FirstOrDefault(u => u.Username == user && u.PasswordHash == pass);

            if (dbUser != null)
            {
                // Global State එකට User ව දාගන්නවා
                AppState.CurrentUser = dbUser;

                // Login පැනල් එක හංගලා Float අහන පැනල් එක පෙන්නනවා
                panelLogin.Visibility = Visibility.Collapsed;
                panelFloat.Visibility = Visibility.Visible;

                lblWelcome.Text = $"Welcome, {dbUser.Username} ({dbUser.Role})";
                txtFloatAmount.Focus();
            }
            else
            {
                MessageBox.Show("Invalid Username or Password!", "Login Failed", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnStartShift_Click(object sender, RoutedEventArgs e)
        {
            if (decimal.TryParse(txtFloatAmount.Text, out decimal floatAmt))
            {
                // අලුත් Shift එකක් Database එකට දානවා
                ShiftSession newShift = new ShiftSession
                {
                    UserID = AppState.CurrentUser.UserID,
                    StartTime = DateTime.Now,
                    FloatAmount = floatAmt,
                    Status = "Open"
                };

                db.ShiftSessions.Add(newShift);
                db.SaveChanges();

                // Global State එකට Shift එක දාගන්නවා
                AppState.CurrentSession = newShift;

                // Sales Window එක ඕපන් කරලා මේක වහනවා
                SalesWindow salesWin = new SalesWindow();
                salesWin.Show();
                this.Close();
            }
            else
            {
                MessageBox.Show("Please enter a valid Float Amount!", "Warning", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
    }
}