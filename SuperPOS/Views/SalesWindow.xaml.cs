using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using SuperPOS.Data;
using SuperPOS.Models;

namespace SuperPOS.Views
{
    public partial class SalesWindow : Window
    {
        private PosDbContext db = new PosDbContext();
        private ObservableCollection<CartItem> cartList;

        // 🔴 අලුත් Hold ක්‍රමය සඳහා පන්තිය සහ List එක
        public class HeldOrder
        {
            public string HoldID { get; set; }
            public string Time { get; set; }
            public int ItemCount { get; set; }
            public decimal Total { get; set; }
            public ObservableCollection<CartItem> CartData { get; set; }
        }
        private List<HeldOrder> heldOrdersList = new List<HeldOrder>();
        private int holdCounter = 1;

        private bool isDiscountAuthorized = false;
        private bool isExchangeMode = false; // 🔴 Exchange Mode සඳහා

        public SalesWindow()
        {
            InitializeComponent();
            cartList = new ObservableCollection<CartItem>();
            dgCart.ItemsSource = cartList;

            EnsureMiscItemExists();
            LoadQuickItems();
            txtBarcode.Focus();
        }

        private void EnsureMiscItemExists()
        {
            var misc = db.Items.FirstOrDefault(i => i.Barcode == "MISC");
            if (misc == null)
            {
                db.Items.Add(new Item { Barcode = "MISC", ItemName = "Custom / Misc Item", CostPrice = 0, SalePrice = 0, Quantity = 9999, MinStockLevel = 0 });
                db.SaveChanges();
            }
        }

        private void LoadQuickItems()
        {
            var items = db.Items.Where(i => i.Barcode != "MISC").Take(30).ToList();
            foreach (var item in items)
            {
                Button btn = new Button
                {
                    Content = new TextBlock { Text = $"{item.ItemName}\nRs.{item.SalePrice}", TextAlignment = TextAlignment.Center, TextWrapping = TextWrapping.Wrap },
                    Tag = item.Barcode,
                    Margin = new Thickness(5),
                    Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#3498DB")),
                    Foreground = Brushes.White,
                    FontWeight = FontWeights.Bold,
                    Cursor = Cursors.Hand
                };
                btn.Click += QuickItem_Click;
                quickItemsPanel.Children.Add(btn);
            }
        }

        private void QuickItem_Click(object sender, RoutedEventArgs e)
        {
            Button btn = sender as Button;
            ProcessBarcode(btn.Tag.ToString());
            txtBarcode.Focus();
        }

        private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.F4) { e.Handled = true; BtnHold_Click(null, null); }
            else if (e.Key == Key.F5) { e.Handled = true; BtnResume_Click(null, null); }
            else if (e.Key == Key.F6) { e.Handled = true; BtnShowCustomItem_Click(null, null); }
            else if (e.Key == Key.F7) { e.Handled = true; BtnHistory_Click(null, null); }
            else if (e.Key == Key.F8) { e.Handled = true; BtnRefund_Click(null, null); }
            else if (e.Key == Key.F9) { e.Handled = true; BtnExchangeMode_Click(null, null); }
            else if (e.Key == Key.F12) { e.Handled = true; BtnPay_Click(null, null); }
            else if (e.Key == Key.Escape) { e.Handled = true; BtnClearBill_Click(null, null); }
            else if (e.Key == Key.F10) { e.Handled = true; BtnEndShift_Click(null, null); }
        }

        // 🔴 F9 එබුවම Exchange Mode එක On/Off වෙනවා
        private void BtnExchangeMode_Click(object sender, RoutedEventArgs e)
        {
            isExchangeMode = !isExchangeMode;
            lblExchangeMode.Visibility = isExchangeMode ? Visibility.Visible : Visibility.Collapsed;
            txtBarcode.Focus();
        }

        private void txtSearchName_TextChanged(object sender, TextChangedEventArgs e)
        {
            string keyword = txtSearchName.Text.Trim();
            if (keyword.Length > 0)
            {
                var matches = db.Items.Where(i => i.ItemName.Contains(keyword) && i.Barcode != "MISC").Take(10).ToList();
                if (matches.Count > 0)
                {
                    lstSearchResults.ItemsSource = matches;
                    searchPopup.IsOpen = true;
                }
                else
                {
                    searchPopup.IsOpen = false;
                }
            }
            else
            {
                searchPopup.IsOpen = false;
            }
        }

        private void lstSearchResults_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (lstSearchResults.SelectedItem is Item selectedItem)
            {
                ProcessBarcode(selectedItem.Barcode);
                searchPopup.IsOpen = false;
                txtSearchName.Clear();
                txtBarcode.Focus();
            }
        }

        private void BtnShowCustomItem_Click(object sender, RoutedEventArgs e)
        {
            overlayCustomItem.Visibility = Visibility.Visible;
            txtCustomName.Focus();
        }

        private void BtnAddCustom_Click(object sender, RoutedEventArgs e)
        {
            if (decimal.TryParse(txtCustomPrice.Text, out decimal price) && !string.IsNullOrWhiteSpace(txtCustomName.Text))
            {
                var miscItem = db.Items.FirstOrDefault(i => i.Barcode == "MISC");

                CartItem newItem = new CartItem
                {
                    ItemID = miscItem.ItemID,
                    ItemName = txtCustomName.Text + " (Custom)",
                    UnitPrice = price,
                    Quantity = 1,
                    Discount = 0
                };

                newItem.PropertyChanged += CartItem_PropertyChanged;
                cartList.Add(newItem);
                CalculateTotals();

                overlayCustomItem.Visibility = Visibility.Collapsed;
                txtCustomName.Clear();
                txtCustomPrice.Clear();
                txtBarcode.Focus();
            }
            else
            {
                MessageBox.Show("Please enter a valid Name and Price!", "Invalid Data", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void BtnCancelCustom_Click(object sender, RoutedEventArgs e)
        {
            overlayCustomItem.Visibility = Visibility.Collapsed;
            txtCustomName.Clear();
            txtCustomPrice.Clear();
            txtBarcode.Focus();
        }

        private void txtBarcode_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                string barcode = txtBarcode.Text.Trim();
                if (!string.IsNullOrEmpty(barcode)) { ProcessBarcode(barcode); }
                txtBarcode.Clear();
            }
        }

        private void ProcessBarcode(string barcode)
        {
            var item = db.Items.FirstOrDefault(i => i.Barcode == barcode);

            if (item != null)
            {
                // Exchange Mode එකේ නම් Stock බලන්න ඕනේ නෑ
                if (item.Quantity <= 0 && !isExchangeMode)
                {
                    MessageBox.Show($"{item.ItemName} Out of Stock! (තොග අවසන්)", "Warning", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // Exchange Mode එකේ නම් Qty එක -1 කරනවා. නැත්නම් +1 කරනවා.
                int qtyToAdd = isExchangeMode ? -1 : 1;
                string itemNamePrefix = isExchangeMode ? "[RETURN] " : "";

                var existingItem = cartList.FirstOrDefault(c => c.ItemID == item.ItemID && Math.Sign(c.Quantity) == Math.Sign(qtyToAdd));

                if (existingItem != null)
                {
                    existingItem.Quantity += qtyToAdd;
                }
                else
                {
                    CartItem newItem = new CartItem
                    {
                        ItemID = item.ItemID,
                        ItemName = itemNamePrefix + item.ItemName,
                        UnitPrice = item.SalePrice,
                        Quantity = qtyToAdd,
                        Discount = 0
                    };
                    newItem.PropertyChanged += CartItem_PropertyChanged;
                    cartList.Add(newItem);
                }

                CalculateTotals();

                if (isExchangeMode)
                {
                    lblStatus.Text = $"{item.ItemName} Accepted for Return!";
                    lblStatus.Foreground = Brushes.Orange;
                    isExchangeMode = false;
                    lblExchangeMode.Visibility = Visibility.Collapsed;
                }
                else
                {
                    lblStatus.Text = $"{item.ItemName} Added!";
                    lblStatus.Foreground = Brushes.Green;
                }
            }
            else
            {
                lblStatus.Text = "Item Not Found!";
                lblStatus.Foreground = Brushes.Red;
            }
        }

        private void CartItem_PropertyChanged(object sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            if (e.PropertyName == "SubTotal") CalculateTotals();
        }

        private void BtnRemoveItem_Click(object sender, RoutedEventArgs e)
        {
            if (dgCart.SelectedItem is CartItem selectedItem)
            {
                cartList.Remove(selectedItem);
                CalculateTotals();
                txtBarcode.Focus();
            }
        }

        private void CalculateTotals()
        {
            decimal grossTotal = cartList.Sum(c => c.SubTotal);
            txtGrossTotal.Text = grossTotal.ToString("N2");
            decimal.TryParse(txtDiscount.Text, out decimal discount);
            decimal netTotal = grossTotal - discount;
            if (netTotal < 0) netTotal = 0;
            txtNetTotal.Text = netTotal.ToString("N2");
        }

        private void txtDiscount_TextChanged(object sender, TextChangedEventArgs e)
        {
            decimal.TryParse(txtDiscount.Text, out decimal discountAmt);

            if (discountAmt > 0 && AppState.CurrentUser != null && AppState.CurrentUser.Role != "Admin" && !isDiscountAuthorized)
            {
                PinAuthWindow pinWin = new PinAuthWindow();
                pinWin.ShowDialog();

                if (pinWin.IsAuthorized)
                {
                    isDiscountAuthorized = true;
                }
                else
                {
                    txtDiscount.TextChanged -= txtDiscount_TextChanged;
                    txtDiscount.Text = "0";
                    txtDiscount.TextChanged += txtDiscount_TextChanged;
                    return;
                }
            }
            CalculateTotals();
        }

        // 🔴 1. Hold කරන බොත්තම (F4) - Token Print වීමත් සමග
        private void BtnHold_Click(object sender, RoutedEventArgs e)
        {
            if (cartList.Count > 0)
            {
                HeldOrder newHold = new HeldOrder
                {
                    HoldID = "Hold #" + holdCounter,
                    Time = DateTime.Now.ToString("HH:mm:ss"),
                    ItemCount = cartList.Sum(c => Math.Abs(c.Quantity)), // Total item lines
                    Total = cartList.Sum(c => c.SubTotal),
                    CartData = new ObservableCollection<CartItem>(cartList)
                };

                heldOrdersList.Add(newHold);
                holdCounter++;

                // Token එක ප්‍රින්ට් කරනවා
                PrintHoldToken(newHold);

                cartList.Clear();
                txtDiscount.Text = "0";
                CalculateTotals();

                lblStatus.Text = $"Cart Held as {newHold.HoldID} (F4)";
                lblStatus.Foreground = Brushes.Orange;
                txtBarcode.Focus();
            }
        }

        // 🔴 2. Resume කරන බොත්තම (F5) - List එක පෙන්වීම
        private void BtnResume_Click(object sender, RoutedEventArgs e)
        {
            if (heldOrdersList.Count == 0)
            {
                MessageBox.Show("There are no held bills!", "Info", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            if (cartList.Count > 0)
            {
                MessageBox.Show("Please clear or pay the current cart before resuming a held bill.", "Warning", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            dgHeldBills.ItemsSource = null;
            dgHeldBills.ItemsSource = heldOrdersList;
            overlayHoldList.Visibility = Visibility.Visible;
        }

        // 🔴 3. Popup එකෙන් බිලක් තෝරලා RESUME එබුවම
        private void BtnResumeSelected_Click(object sender, RoutedEventArgs e)
        {
            if (dgHeldBills.SelectedItem is HeldOrder selectedHold)
            {
                cartList = selectedHold.CartData;
                foreach (var item in cartList)
                {
                    item.PropertyChanged -= CartItem_PropertyChanged;
                    item.PropertyChanged += CartItem_PropertyChanged;
                }

                dgCart.ItemsSource = cartList;
                CalculateTotals();

                heldOrdersList.Remove(selectedHold);

                lblStatus.Text = $"{selectedHold.HoldID} Resumed! (F5)";
                lblStatus.Foreground = Brushes.Green;

                overlayHoldList.Visibility = Visibility.Collapsed;
                txtBarcode.Focus();
            }
            else
            {
                MessageBox.Show("Please select a bill from the list to resume.", "Warning", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        // 🔴 4. Popup එක Cancel කරොත්
        private void BtnCancelHoldList_Click(object sender, RoutedEventArgs e)
        {
            overlayHoldList.Visibility = Visibility.Collapsed;
            txtBarcode.Focus();
        }

        // 🔴 5. Hold Token එක Print කරන කේතය
        private void PrintHoldToken(HeldOrder holdOrder)
        {
            var settings = db.ShopSettings.FirstOrDefault(s => s.ID == 1);
            string printerName = settings?.DefaultPrinterName ?? "";
            string shopName = settings?.ShopName ?? "MY SUPER POS";

            System.Drawing.Printing.PrintDocument printDoc = new System.Drawing.Printing.PrintDocument();

            if (!string.IsNullOrEmpty(printerName))
            {
                printDoc.PrinterSettings.PrinterName = printerName;
            }

            printDoc.PrintPage += (sender, e) =>
            {
                System.Drawing.Graphics graphics = e.Graphics;

                System.Drawing.Font fontRegular = new System.Drawing.Font("Courier New", 10);
                System.Drawing.Font fontBold = new System.Drawing.Font("Courier New", 12, System.Drawing.FontStyle.Bold);
                System.Drawing.Font fontTitle = new System.Drawing.Font("Courier New", 16, System.Drawing.FontStyle.Bold);

                System.Drawing.Brush brush = System.Drawing.Brushes.Black;
                int startX = 10;
                int startY = 10;
                int offset = 0;

                graphics.DrawString(shopName, fontBold, brush, startX + 20, startY + offset);
                offset += 25;

                graphics.DrawString("--- HOLD TOKEN ---", fontBold, brush, startX + 15, startY + offset);
                offset += 35;

                graphics.DrawString(holdOrder.HoldID, fontTitle, brush, startX + 35, startY + offset);
                offset += 40;

                graphics.DrawString($"Time  : {holdOrder.Time}", fontRegular, brush, startX, startY + offset);
                offset += 20;
                graphics.DrawString($"Items : {holdOrder.ItemCount}", fontRegular, brush, startX, startY + offset);
                offset += 20;
                graphics.DrawString($"Total : Rs. {holdOrder.Total:F2}", fontBold, brush, startX, startY + offset);
                offset += 30;

                graphics.DrawString("Please show this token", fontRegular, brush, startX, startY + offset);
                offset += 15;
                graphics.DrawString("at the counter to pay.", fontRegular, brush, startX, startY + offset);
            };

            try
            {
                printDoc.Print();
            }
            catch (Exception)
            {
                // No printer found, just ignore and continue
            }
        }

        private void BtnPay_Click(object sender, RoutedEventArgs e)
        {
            if (cartList.Count == 0) return;

            try
            {
                string billNo = "INV-" + DateTime.Now.ToString("yyyyMMddHHmmss");
                decimal.TryParse(txtGrossTotal.Text, out decimal totalAmt);
                decimal.TryParse(txtDiscount.Text, out decimal discountAmt);
                decimal.TryParse(txtNetTotal.Text, out decimal netAmt);
                string payMode = (cmbPaymentMode.SelectedItem as ComboBoxItem)?.Content.ToString();

                Sale newSale = new Sale
                {
                    BillNumber = billNo,
                    SaleDate = DateTime.Now,
                    TotalAmount = totalAmt,
                    DiscountAmount = discountAmt,
                    NetAmount = netAmt,
                    PaymentMode = payMode,
                    CashierID = AppState.CurrentUser != null ? AppState.CurrentUser.UserID : 1
                };

                db.Sales.Add(newSale);

                foreach (var cItem in cartList)
                {
                    newSale.SalesDetails = newSale.SalesDetails ?? new List<SalesDetail>();
                    newSale.SalesDetails.Add(new SalesDetail
                    {
                        ItemID = cItem.ItemID,
                        Quantity = cItem.Quantity,
                        UnitPrice = cItem.UnitPrice,
                        SubTotal = cItem.SubTotal
                    });

                    if (cItem.ItemID != db.Items.FirstOrDefault(i => i.Barcode == "MISC")?.ItemID)
                    {
                        var dbItem = db.Items.Find(cItem.ItemID);
                        if (dbItem != null) dbItem.Quantity -= cItem.Quantity;
                    }
                }

                db.SaveChanges();

                var itemsToPrint = new List<CartItem>(cartList);
                PrintReceipt(billNo, totalAmt, discountAmt, netAmt, payMode, itemsToPrint);

                MessageBox.Show($"Payment Successful!\nBill No: {billNo}\nAmount: Rs.{netAmt}", "Success", MessageBoxButton.OK, MessageBoxImage.Information);

                BtnClearBill_Click(null, null);

                isDiscountAuthorized = false;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error processing payment: " + ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnClearBill_Click(object sender, RoutedEventArgs e)
        {
            cartList.Clear();

            txtDiscount.TextChanged -= txtDiscount_TextChanged;
            txtDiscount.Text = "0";
            txtDiscount.TextChanged += txtDiscount_TextChanged;

            CalculateTotals();
            lblStatus.Text = "Ready...";
            txtBarcode.Focus();

            isDiscountAuthorized = false;
        }

        private void BtnHistory_Click(object sender, RoutedEventArgs e)
        {
            SalesHistoryWindow historyWin = new SalesHistoryWindow();
            historyWin.ShowDialog();
        }

        private void BtnRefund_Click(object sender, RoutedEventArgs e)
        {
            SalesReturnWindow rw = new SalesReturnWindow();
            rw.ShowDialog();
        }

        private void BtnEndShift_Click(object sender, RoutedEventArgs e)
        {
            if (MessageBox.Show("Are you sure you want to END the Shift?", "Confirm", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
            {
                EndShiftWindow endWin = new EndShiftWindow();
                endWin.ShowDialog();
            }
        }

        private void PrintReceipt(string billNo, decimal totalAmt, decimal discountAmt, decimal netAmt, string payMode, List<CartItem> printedItems)
        {
            var settings = db.ShopSettings.FirstOrDefault(s => s.ID == 1);
            string printerName = settings?.DefaultPrinterName ?? "";
            int paperSize = settings?.PaperSizeMM ?? 58;
            string greeting = settings?.GreetingMessage ?? "Thank You!";

            System.Drawing.Printing.PrintDocument printDoc = new System.Drawing.Printing.PrintDocument();

            if (!string.IsNullOrEmpty(printerName))
            {
                printDoc.PrinterSettings.PrinterName = printerName;
            }

            printDoc.PrintPage += (sender, e) =>
            {
                System.Drawing.Graphics graphics = e.Graphics;

                int fontSize = paperSize == 80 ? 10 : 8;
                int startX = paperSize == 80 ? 20 : 5;

                System.Drawing.Font fontRegular = new System.Drawing.Font("Courier New", fontSize);
                System.Drawing.Font fontBold = new System.Drawing.Font("Courier New", fontSize + 1, System.Drawing.FontStyle.Bold);
                System.Drawing.Font fontTitle = new System.Drawing.Font("Courier New", fontSize + 4, System.Drawing.FontStyle.Bold);

                System.Drawing.Brush brush = System.Drawing.Brushes.Black;
                int startY = 10;
                int offset = 0;

                graphics.DrawString("MY SUPER POS", fontTitle, brush, startX + 30, startY + offset);
                offset += (fontSize * 3);

                graphics.DrawString($"Bill : {billNo}", fontRegular, brush, startX, startY + offset);
                offset += (fontSize * 2);
                graphics.DrawString($"Date : {DateTime.Now:yyyy-MM-dd HH:mm}", fontRegular, brush, startX, startY + offset);
                offset += (fontSize * 2);

                string cashierName = AppState.CurrentUser != null ? AppState.CurrentUser.Username : "Admin";
                graphics.DrawString($"Cashier: {cashierName}", fontRegular, brush, startX, startY + offset);
                offset += (fontSize * 2);

                string lineSeparator = paperSize == 80 ? "------------------------------------------------" : "---------------------------------";

                graphics.DrawString(lineSeparator, fontRegular, brush, startX, startY + offset);
                offset += (fontSize * 2);
                graphics.DrawString("Item          Qty    Price   Total", fontBold, brush, startX, startY + offset);
                offset += (fontSize * 2);
                graphics.DrawString(lineSeparator, fontRegular, brush, startX, startY + offset);
                offset += (fontSize * 2);

                foreach (var item in printedItems)
                {
                    string name = item.ItemName.Length > 10 ? item.ItemName.Substring(0, 10) : item.ItemName.PadRight(10);
                    string line = $"{name} {item.Quantity.ToString().PadLeft(3)} {item.UnitPrice.ToString("F0").PadLeft(7)} {item.SubTotal.ToString("F0").PadLeft(8)}";

                    graphics.DrawString(line, fontRegular, brush, startX, startY + offset);
                    offset += (fontSize * 2);
                }

                graphics.DrawString(lineSeparator, fontRegular, brush, startX, startY + offset);
                offset += (fontSize * 2);

                graphics.DrawString($"Total   : {totalAmt.ToString("F2").PadLeft(10)}", fontRegular, brush, startX + 20, startY + offset);
                offset += (fontSize * 2);
                graphics.DrawString($"Discount: {discountAmt.ToString("F2").PadLeft(10)}", fontRegular, brush, startX + 20, startY + offset);
                offset += (fontSize * 2);
                graphics.DrawString($"NET     : {netAmt.ToString("F2").PadLeft(10)}", fontBold, brush, startX + 20, startY + offset);
                offset += (fontSize * 3);

                graphics.DrawString(greeting, fontBold, brush, startX + 15, startY + offset);
            };

            try
            {
                printDoc.Print();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Printing Failed. Check Printer Settings.\nError: " + ex.Message, "Print Error", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
    }
}