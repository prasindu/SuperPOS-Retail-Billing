using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Microsoft.EntityFrameworkCore;
using SuperPOS.Data;
using SuperPOS.Models;
using System.Drawing.Printing;
using System.Drawing;

namespace SuperPOS.Views
{
    public partial class SalesHistoryWindow : Window
    {
        private PosDbContext db = new PosDbContext();
        private Sale selectedSale = null;

        public SalesHistoryWindow()
        {
            InitializeComponent();
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            dpFilterDate.SelectedDate = DateTime.Today; // ඕපන් වෙද්දි අද දවසේ බිල් ටික ලෝඩ් වෙනවා
        }

        private void BtnToday_Click(object sender, RoutedEventArgs e)
        {
            dpFilterDate.SelectedDate = DateTime.Today;
        }

        private void dpFilterDate_SelectedDateChanged(object sender, SelectionChangedEventArgs e)
        {
            LoadSales();
        }

        private void txtSearchBill_TextChanged(object sender, TextChangedEventArgs e)
        {
            LoadSales();
        }

        // 🔴 Database එකෙන් බිල් හොයලා DataGrid එකට දාන Method එක
        private void LoadSales()
        {
            string keyword = txtSearchBill.Text.Trim();
            DateTime? selectedDate = dpFilterDate.SelectedDate;

            var query = db.Sales.AsQueryable();

            // Date එකක් තෝරලා තියෙනවා නම් ඒ දවසට අදාළව ෆිල්ටර් කරනවා
            if (selectedDate.HasValue)
            {
                query = query.Where(s => s.SaleDate.Date == selectedDate.Value.Date);
            }

            // බිල් අංකයක් ගහලා තියෙනවා නම් ඒකෙන් ෆිල්ටර් කරනවා
            if (!string.IsNullOrEmpty(keyword))
            {
                query = query.Where(s => s.BillNumber.Contains(keyword));
            }

            dgSales.ItemsSource = query.OrderByDescending(s => s.SaleDate).ToList();

            // ලිස්ට් එක අලුත් වෙද්දි දකුණු පැත්තේ Details ටික Clear කරනවා
            dgDetails.ItemsSource = null;
            selectedSale = null;
        }

        // 🔴 වම් පැත්තෙන් බිලක් තේරුවම දකුණු පැත්තේ බඩු ටික පෙන්නනවා
        private void dgSales_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (dgSales.SelectedItem is Sale sale)
            {
                selectedSale = sale;

                // SaleDetails ටික ගන්නවා (Item එකත් එක්කම Join කරලා)
                var details = db.SalesDetails
                                .Include(d => d.Item) // Microsoft.EntityFrameworkCore අවශ්‍යයි
                                .Where(d => d.SaleID == sale.SaleID)
                                .ToList();

                dgDetails.ItemsSource = details;
            }
        }

        // 🔴 REPRINT BUTTON එක
        private void BtnReprint_Click(object sender, RoutedEventArgs e)
        {
            if (selectedSale == null)
            {
                MessageBox.Show("Please select a bill from the list to reprint.", "Warning", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (MessageBox.Show($"Are you sure you want to reprint Bill: {selectedSale.BillNumber}?", "Confirm Reprint", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
            {
                // Print එකට යවන්න Item List එක හදාගන්නවා
                var details = dgDetails.ItemsSource as List<SalesDetail>;
                if (details != null)
                {
                    ReprintReceipt(selectedSale, details);
                }
            }
        }

        // 🔴 පරණ බිල ආයෙත් ප්‍රින්ට් කරන කේතය (SalesWindow එකේ තිබ්බ කේතයමයි)
        private void ReprintReceipt(Sale sale, List<SalesDetail> details)
        {
            var settings = db.ShopSettings.FirstOrDefault(s => s.ID == 1);
            string printerName = settings?.DefaultPrinterName ?? "";
            int paperSize = settings?.PaperSizeMM ?? 58;
            string greeting = settings?.GreetingMessage ?? "Thank You!";

            PrintDocument printDoc = new PrintDocument();
            if (!string.IsNullOrEmpty(printerName)) printDoc.PrinterSettings.PrinterName = printerName;

            printDoc.PrintPage += (sender, e) =>
            {
                Graphics graphics = e.Graphics;

                int fontSize = paperSize == 80 ? 10 : 8;
                int startX = paperSize == 80 ? 20 : 5;

                Font fontRegular = new Font("Courier New", fontSize);
                Font fontBold = new Font("Courier New", fontSize + 1, System.Drawing.FontStyle.Bold);
                Font fontTitle = new Font("Courier New", fontSize + 4, System.Drawing.FontStyle.Bold);

                Brush brush = Brushes.Black;
                int startY = 10;
                int offset = 0;

                graphics.DrawString("MY SUPER POS", fontTitle, brush, startX + 30, startY + offset);
                offset += (fontSize * 3);

                // *මෙය රී-ප්‍රින්ට් එකක් බව පෙන්වන්න පොඩි සටහනක්*
                graphics.DrawString("*** DUPLICATE COPY ***", fontBold, brush, startX + 15, startY + offset);
                offset += (fontSize * 2);

                graphics.DrawString($"Bill : {sale.BillNumber}", fontRegular, brush, startX, startY + offset);
                offset += (fontSize * 2);
                graphics.DrawString($"Date : {sale.SaleDate:yyyy-MM-dd HH:mm}", fontRegular, brush, startX, startY + offset);
                offset += (fontSize * 2);

                string lineSeparator = paperSize == 80 ? "------------------------------------------------" : "---------------------------------";

                graphics.DrawString(lineSeparator, fontRegular, brush, startX, startY + offset);
                offset += (fontSize * 2);
                graphics.DrawString("Item          Qty    Price   Total", fontBold, brush, startX, startY + offset);
                offset += (fontSize * 2);
                graphics.DrawString(lineSeparator, fontRegular, brush, startX, startY + offset);
                offset += (fontSize * 2);

                foreach (var item in details)
                {
                    // Item එකේ නම නැත්නම් "Deleted Item" කියලා වැටෙන්න හදනවා
                    string rawName = item.Item != null ? item.Item.ItemName : "Unknown Item";
                    string name = rawName.Length > 10 ? rawName.Substring(0, 10) : rawName.PadRight(10);

                    string line = $"{name} {item.Quantity.ToString().PadLeft(3)} {item.UnitPrice.ToString("F0").PadLeft(7)} {item.SubTotal.ToString("F0").PadLeft(8)}";

                    graphics.DrawString(line, fontRegular, brush, startX, startY + offset);
                    offset += (fontSize * 2);
                }

                graphics.DrawString(lineSeparator, fontRegular, brush, startX, startY + offset);
                offset += (fontSize * 2);

                graphics.DrawString($"Total   : {sale.TotalAmount.ToString("F2").PadLeft(10)}", fontRegular, brush, startX + 20, startY + offset);
                offset += (fontSize * 2);
                graphics.DrawString($"Discount: {sale.DiscountAmount.ToString("F2").PadLeft(10)}", fontRegular, brush, startX + 20, startY + offset);
                offset += (fontSize * 2);
                graphics.DrawString($"NET     : {sale.NetAmount.ToString("F2").PadLeft(10)}", fontBold, brush, startX + 20, startY + offset);
                offset += (fontSize * 3);

                graphics.DrawString(greeting, fontBold, brush, startX + 15, startY + offset);
            };

            try
            {
                printDoc.Print();
                MessageBox.Show("Reprint Successful!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Printing Failed.\nError: " + ex.Message, "Print Error", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
    }
}