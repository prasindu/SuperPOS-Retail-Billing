using System.Linq;
using System.Windows;
using SuperPOS.Data;

namespace SuperPOS.Views
{
    public partial class PinAuthWindow : Window
    {
        public bool IsAuthorized { get; private set; } = false;
        private PosDbContext db = new PosDbContext();

        public PinAuthWindow()
        {
            InitializeComponent();
            txtPin.Focus();
        }

        private void BtnAuthorize_Click(object sender, RoutedEventArgs e)
        {
            string enteredPin = txtPin.Password;
            // Admin කෙනෙක්ගේ අදාළ PIN එකද කියලා Database එකෙන් බලනවා
            var admin = db.Users.FirstOrDefault(u => u.Role == "Admin" && u.PinNumber == enteredPin);

            if (admin != null)
            {
                IsAuthorized = true;
                this.Close();
            }
            else
            {
                MessageBox.Show("Invalid PIN! Authorization Denied.", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                txtPin.Clear();
            }
        }
    }
}