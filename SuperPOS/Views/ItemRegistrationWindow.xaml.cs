using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using BarcodeStandard;
using SkiaSharp;
using SuperPOS.Data;
using SuperPOS.Models;

namespace SuperPOS.Views
{
    public partial class ItemRegistrationWindow : Window
    {
        private PosDbContext db = new PosDbContext();

        // අලුතින් එකතු කළ Variable එක (Edit කරන්න)
        private Item selectedItem = null;

        public ItemRegistrationWindow()
        {
            InitializeComponent();
            LoadItems();
            CheckLowStock(); // Window එක Open වෙද්දි Stock එක චෙක් කරනවා
        }

        private void LoadItems()
        {
            dgItems.ItemsSource = db.Items.ToList();
        }

        // 🔴 1. Low Stock Alert එක
        private void CheckLowStock()
        {
            var lowStockItems = db.Items.Where(i => i.Quantity <= i.MinStockLevel).ToList();

            if (lowStockItems.Count > 0)
            {
                string message = "පහත භාණ්ඩ වල තොග අවසන් වෙමින් පවතී:\n\n";
                foreach (var item in lowStockItems)
                {
                    message += $"- {item.ItemName} (ඉතිරිව ඇත්තේ: {item.Quantity})\n";
                }

                MessageBox.Show(message, "Low Stock Alert 🔴", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void BtnSaveItem_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(txtItemName.Text) ||
                    string.IsNullOrWhiteSpace(txtSalePrice.Text) ||
                    string.IsNullOrWhiteSpace(txtQty.Text))
                {
                    MessageBox.Show("Please enter all required details!", "Validation Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                string barcode = txtBarcode.Text.Trim();

                if (string.IsNullOrEmpty(barcode))
                {
                    barcode = DateTime.Now.ToString("yyyyMMddHHmmss");
                }

                // 🔴 2. Add / Edit Logic එක
                if (selectedItem == null)
                {
                    // අලුත් Item එකක් Add කිරීම
                    Item newItem = new Item
                    {
                        Barcode = barcode,
                        ItemName = txtItemName.Text,
                        CostPrice = decimal.Parse(txtCostPrice.Text),
                        SalePrice = decimal.Parse(txtSalePrice.Text),
                        Quantity = int.Parse(txtQty.Text),
                        MinStockLevel = int.Parse(txtMinStock.Text)
                    };

                    db.Items.Add(newItem);
                    MessageBox.Show("Item added successfully!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                else
                {
                    // තියෙන Item එකක් Edit / Update කිරීම
                    selectedItem.Barcode = barcode;
                    selectedItem.ItemName = txtItemName.Text;
                    selectedItem.CostPrice = decimal.Parse(txtCostPrice.Text);
                    selectedItem.SalePrice = decimal.Parse(txtSalePrice.Text);
                    selectedItem.Quantity = int.Parse(txtQty.Text);
                    selectedItem.MinStockLevel = int.Parse(txtMinStock.Text);

                    db.Items.Update(selectedItem);
                    MessageBox.Show("Item updated successfully!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
                }

                db.SaveChanges();

                GenerateAndDisplayBarcode(barcode);

                ClearForm();
                LoadItems();
                CheckLowStock(); // Save කරාට පස්සෙත් අයෙත් check කරනවා
            }
            catch (Exception ex)
            {
                MessageBox.Show("An error occurred!\nDetails: " + ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void GenerateAndDisplayBarcode(string barcodeData)
        {
            try
            {
                Barcode barcode = new Barcode();
                barcode.IncludeLabel = true;

                SKImage skImage = barcode.Encode(BarcodeStandard.Type.Code128, barcodeData, SKColors.Black, SKColors.White, 300, 100);

                using (var data = skImage.Encode(SKEncodedImageFormat.Png, 100))
                using (var stream = data.AsStream())
                {
                    BitmapImage bitmap = new BitmapImage();
                    bitmap.BeginInit();
                    bitmap.CacheOption = BitmapCacheOption.OnLoad;
                    bitmap.StreamSource = stream;
                    bitmap.EndInit();

                    imgBarcode.Source = bitmap;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Problem generating barcode: " + ex.Message, "Barcode Error", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        // 🔴 3. DataGrid එකෙන් Item එකක් තෝරා ගැනීම (Double Click)
        private void dgItems_MouseDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (dgItems.SelectedItem is Item item)
            {
                selectedItem = item; // තෝරාගත් අයිතමය මතක තබාගන්නවා

                txtBarcode.Text = item.Barcode;
                txtItemName.Text = item.ItemName;
                txtCostPrice.Text = item.CostPrice.ToString();
                txtSalePrice.Text = item.SalePrice.ToString();
                txtQty.Text = item.Quantity.ToString();
                txtMinStock.Text = item.MinStockLevel.ToString();

                GenerateAndDisplayBarcode(item.Barcode);
            }
        }

        // 🔴 4. අලුත් Barcode Print කේතය (Settings වලින් Barcode Printer එක අරන් කෙළින්ම Print කරයි)
        private void BtnPrintBarcode_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtBarcode.Text))
            {
                MessageBox.Show("Please generate or select a barcode first!", "Warning", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                // 1. Settings වලින් Barcode Printer එකේ නම ගන්නවා
                var settings = db.ShopSettings.FirstOrDefault(s => s.ID == 1);
                string barcodePrinter = settings?.BarcodePrinterName ?? "";

                if (string.IsNullOrEmpty(barcodePrinter))
                {
                    MessageBox.Show("Please select a Barcode Printer in System Settings first!", "Printer Not Found", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // 2. Qty එකේ තියෙන ගාණ බලලා Copies ගාණ හදාගන්නවා
                int numberOfCopies = 1;
                if (int.TryParse(txtQty.Text, out int qty) && qty > 0)
                {
                    numberOfCopies = qty;
                }

                System.Drawing.Printing.PrintDocument printDoc = new System.Drawing.Printing.PrintDocument();
                printDoc.PrinterSettings.PrinterName = barcodePrinter;
                printDoc.PrinterSettings.Copies = (short)numberOfCopies; // Copies ගාණ දෙනවා

                // 3. Barcode එක ඇඳලා Print එකට යවනවා
                printDoc.PrintPage += (s, ev) =>
                {
                    string barcodeData = txtBarcode.Text;

                    // SkiaSharp හරහා Barcode එක හදනවා
                    BarcodeStandard.Barcode barcodeLib = new BarcodeStandard.Barcode();
                    barcodeLib.IncludeLabel = true;
                    SkiaSharp.SKImage skImage = barcodeLib.Encode(BarcodeStandard.Type.Code128, barcodeData, SkiaSharp.SKColors.Black, SkiaSharp.SKColors.White, 250, 80);

                    // ඒක System.Drawing.Image එකකට හරවලා Print කරනවා
                    using (var data = skImage.Encode(SkiaSharp.SKEncodedImageFormat.Png, 100))
                    using (var stream = data.AsStream())
                    {
                        System.Drawing.Image img = System.Drawing.Image.FromStream(stream);
                        // X, Y පිහිටීම (ස්ටිකර් එකේ මැදට වෙන්න ගලපාගන්න පුළුවන්)
                        ev.Graphics.DrawImage(img, new System.Drawing.Point(10, 10));
                    }
                };

                printDoc.Print();
                MessageBox.Show($"Successfully sent {numberOfCopies} barcode label(s) to the printer!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Barcode Printing Failed.\nError: " + ex.Message, "Print Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnClear_Click(object sender, RoutedEventArgs e)
        {
            ClearForm();
        }

        private void ClearForm()
        {
            selectedItem = null; // Clear කරද්දී තෝරාගත් Item එක අයින් කරනවා

            txtBarcode.Clear();
            txtItemName.Clear();
            txtCostPrice.Clear();
            txtSalePrice.Clear();
            txtQty.Clear();
            txtMinStock.Text = "5";
            txtBarcode.Focus();
        }
    }
}