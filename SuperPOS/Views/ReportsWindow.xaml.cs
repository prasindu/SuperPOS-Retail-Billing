using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using Microsoft.EntityFrameworkCore;
using SuperPOS.Data;
using LiveCharts; // 🔴 LiveCharts අනිවාර්යයි
using LiveCharts.Wpf;

namespace SuperPOS.Views
{
    public partial class ReportsWindow : Window
    {
        private PosDbContext db = new PosDbContext();

        // Charts සඳහා අවශ්‍ය Properties
        public SeriesCollection RevenuePieSeries { get; set; }
        public SeriesCollection TopItemsSeries { get; set; }
        public List<string> TopItemLabels { get; set; }
        public Func<double, string> Formatter { get; set; }

        public ReportsWindow()
        {
            InitializeComponent();

            // Charts පටන් ගන්න කොට හිස්ව හදාගන්නවා
            RevenuePieSeries = new SeriesCollection();
            TopItemsSeries = new SeriesCollection();
            TopItemLabels = new List<string>();
            Formatter = value => "Rs. " + value.ToString("N0");

            // UI එකට මේ Data ලින්ක් කරනවා
            DataContext = this;
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            dpFromDate.SelectedDate = DateTime.Today;
            dpToDate.SelectedDate = DateTime.Today;
            GenerateReport();
        }

        private void DatePicker_SelectedDateChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            GenerateReport();
        }

        private void BtnToday_Click(object sender, RoutedEventArgs e)
        {
            dpFromDate.SelectedDate = DateTime.Today;
            dpToDate.SelectedDate = DateTime.Today;
            GenerateReport();
        }

        private void BtnThisMonth_Click(object sender, RoutedEventArgs e)
        {
            DateTime today = DateTime.Today;
            dpFromDate.SelectedDate = new DateTime(today.Year, today.Month, 1);
            dpToDate.SelectedDate = new DateTime(today.Year, today.Month, DateTime.DaysInMonth(today.Year, today.Month));
            GenerateReport();
        }

        private void GenerateReport()
        {
            if (!dpFromDate.SelectedDate.HasValue || !dpToDate.SelectedDate.HasValue) return;

            DateTime startDate = dpFromDate.SelectedDate.Value.Date;
            DateTime endDate = dpToDate.SelectedDate.Value.Date.AddDays(1).AddTicks(-1);

            try
            {
                var sales = db.Sales.Where(s => s.SaleDate >= startDate && s.SaleDate <= endDate).ToList();

                decimal grossSales = sales.Where(s => s.TotalAmount > 0).Sum(s => s.TotalAmount);
                decimal totalDiscounts = sales.Where(s => s.TotalAmount > 0).Sum(s => s.DiscountAmount);
                decimal totalRefunds = Math.Abs(sales.Where(s => s.TotalAmount < 0).Sum(s => s.TotalAmount));
                decimal netRevenue = sales.Sum(s => s.NetAmount);

                lblGrossSales.Text = $"Rs. {grossSales:N2}";
                lblDiscounts.Text = $"Rs. {totalDiscounts:N2}";
                lblRefunds.Text = $"Rs. {totalRefunds:N2}";
                lblNetRevenue.Text = $"Rs. {netRevenue:N2}";

                // 🔴 1. Pie Chart එක Update කිරීම
                RevenuePieSeries.Clear();
                if (netRevenue > 0 || totalDiscounts > 0 || totalRefunds > 0)
                {
                    RevenuePieSeries.Add(new PieSeries { Title = "Net Revenue", Values = new ChartValues<decimal> { netRevenue }, DataLabels = true });
                    if (totalDiscounts > 0) RevenuePieSeries.Add(new PieSeries { Title = "Discounts", Values = new ChartValues<decimal> { totalDiscounts }, DataLabels = true });
                    if (totalRefunds > 0) RevenuePieSeries.Add(new PieSeries { Title = "Refunds", Values = new ChartValues<decimal> { totalRefunds }, DataLabels = true });
                }

                // 🔴 2. Bar Chart එක Update කිරීම (Top 10 Items)
                TopItemsSeries.Clear();
                TopItemLabels.Clear();

                var topItems = db.SalesDetails
                    .Include(sd => sd.Sale)
                    .Include(sd => sd.Item)
                    .Where(sd => sd.Sale.SaleDate >= startDate && sd.Sale.SaleDate <= endDate && sd.Quantity > 0)
                    .GroupBy(sd => sd.Item.ItemName)
                    .Select(g => new
                    {
                        ItemName = g.Key,
                        TotalRevenue = g.Sum(sd => sd.SubTotal)
                    })
                    .OrderByDescending(x => x.TotalRevenue)
                    .Take(10)
                    .ToList();

                var revenueValues = new ChartValues<decimal>();

                foreach (var item in topItems)
                {
                    // Item එකේ නම දිග වැඩිනම් අකුරු 10 කට කඩනවා Chart එක ලස්සන වෙන්න
                    string shortName = item.ItemName.Length > 12 ? item.ItemName.Substring(0, 12) + ".." : item.ItemName;
                    TopItemLabels.Add(shortName);
                    revenueValues.Add(item.TotalRevenue);
                }

                TopItemsSeries.Add(new ColumnSeries
                {
                    Title = "Revenue",
                    Values = revenueValues,
                    DataLabels = true,
                    LabelPoint = point => "Rs. " + point.Y.ToString("N0") // Bar එක උඩ ගාණ පෙන්වයි
                });
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error generating chart report: " + ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}