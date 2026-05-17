using System.ComponentModel;

namespace SuperPOS.Models // ඔයාගේ project එකේ namespace එකට ගැලපෙන විදිහට මේක තියන්න
{
    public class CartItem : INotifyPropertyChanged
    {
        public int ItemID { get; set; }
        public string ItemName { get; set; }
        public decimal UnitPrice { get; set; }

        private int _quantity;
        public int Quantity
        {
            get { return _quantity; }
            set
            {
                _quantity = value;
                OnPropertyChanged(nameof(Quantity));
                OnPropertyChanged(nameof(SubTotal));
            }
        }

        // 🔴 මේ Discount කොටස තමයි කලින් අඩු වෙලා තිබුණේ
        private decimal _discount;
        public decimal Discount
        {
            get { return _discount; }
            set
            {
                _discount = value;
                OnPropertyChanged(nameof(Discount));
                OnPropertyChanged(nameof(SubTotal));
            }
        }

        // SubTotal එක හැදෙන්නේ මිලෙන් Discount එක අඩු වෙලා
        public decimal SubTotal => (UnitPrice * Quantity) - Discount;

        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged(string name) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}