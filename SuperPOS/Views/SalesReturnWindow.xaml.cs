using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Microsoft.EntityFrameworkCore;
using SuperPOS.Data;
using SuperPOS.Models;

namespace SuperPOS.Views
{
    public partial class SalesReturnWindow : Window
    {
        private PosDbContext db = new PosDbContext();
        private Sale currentSale = null;
        private SalesDetail selectedDetail = null;

        public SalesReturnWindow()
        {
            InitializeComponent();
        }

        private void BtnSearchBill_Click(object sender, RoutedEventArgs e)
        {
            string billNo = txtBillNo.Text.Trim();
            if (string.IsNullOrEmpty(billNo)) return;

            currentSale = db.Sales
                            .Include(s => s.SalesDetails)
                            .ThenInclude(d => d.Item)
                            .FirstOrDefault(s => s.BillNumber == billNo);

            if (currentSale != null)
            {
                lblBillInfo.Text = $"Bill Date: {currentSale.SaleDate:yyyy-MM-dd HH:mm} | Total: Rs. {currentSale.NetAmount:N2}";
                dgBillItems.ItemsSource = currentSale.SalesDetails.ToList();
                ClearSelection();
            }
            else
            {
                MessageBox.Show("Bill Not Found! Please check the Bill Number.", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                dgBillItems.ItemsSource = null;
                lblBillInfo.Text = "Bill Date: - | Total: Rs. 0.00";
            }
        }

        private void dgBillItems_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (dgBillItems.SelectedItem is SalesDetail detail)
            {
                selectedDetail = detail;
                lblSelectedItem.Text = $"Selected Item: {detail.Item.ItemName} (Sold: {detail.Quantity})";
                txtReturnQty.Text = "1";
                txtReturnQty.Focus();
            }
        }

        private void txtReturnQty_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (selectedDetail != null && int.TryParse(txtReturnQty.Text, out int returnQty))
            {
                if (returnQty > selectedDetail.Quantity)
                {
                    MessageBox.Show("Cannot return more than the sold quantity!", "Warning", MessageBoxButton.OK, MessageBoxImage.Warning);
                    txtReturnQty.Text = selectedDetail.Quantity.ToString();
                    return;
                }

                decimal refundAmount = returnQty * selectedDetail.UnitPrice;
                lblRefundAmount.Text = $"Refund: Rs. {refundAmount:N2}";
            }
            else
            {
                lblRefundAmount.Text = "Refund: Rs. 0.00";
            }
        }

        private void BtnProcessRefund_Click(object sender, RoutedEventArgs e)
        {
            if (selectedDetail == null)
            {
                MessageBox.Show("Please select an item to return.", "Warning", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (int.TryParse(txtReturnQty.Text, out int returnQty) && returnQty > 0 && returnQty <= selectedDetail.Quantity)
            {
                try
                {
                    decimal refundAmount = returnQty * selectedDetail.UnitPrice;

                    Sale returnSale = new Sale
                    {
                        BillNumber = "RET-" + currentSale.BillNumber + "-" + DateTime.Now.ToString("HHmmss"),
                        SaleDate = DateTime.Now,
                        TotalAmount = -refundAmount,
                        DiscountAmount = 0,
                        NetAmount = -refundAmount,
                        PaymentMode = "Cash Refund",
                        CashierID = AppState.CurrentUser != null ? AppState.CurrentUser.UserID : 1
                    };

                    db.Sales.Add(returnSale);

                    SalesDetail returnDetail = new SalesDetail
                    {
                        ItemID = selectedDetail.ItemID,
                        Quantity = -returnQty,
                        UnitPrice = selectedDetail.UnitPrice,
                        SubTotal = -refundAmount
                    };

                    returnSale.SalesDetails = new System.Collections.Generic.List<SalesDetail> { returnDetail };

                    var dbItem = db.Items.Find(selectedDetail.ItemID);
                    if (dbItem != null)
                    {
                        dbItem.Quantity += returnQty;
                    }

                    db.SaveChanges();

                    MessageBox.Show($"Return Processed Successfully!\nPlease refund Rs. {refundAmount:N2} to the customer.", "Refund Success", MessageBoxButton.OK, MessageBoxImage.Information);

                    txtBillNo.Clear();
                    dgBillItems.ItemsSource = null;
                    lblBillInfo.Text = "Bill Date: - | Total: Rs. 0.00";
                    ClearSelection();
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Error processing return: " + ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            else
            {
                MessageBox.Show("Invalid Return Quantity!", "Error", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void ClearSelection()
        {
            selectedDetail = null;
            lblSelectedItem.Text = "Selected Item: None";
            txtReturnQty.Text = "";
            lblRefundAmount.Text = "Refund: Rs. 0.00";
        }
    }
}