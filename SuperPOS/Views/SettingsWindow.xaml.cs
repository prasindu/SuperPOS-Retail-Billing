using System;
using System.Drawing.Printing;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using SuperPOS.Data;
using SuperPOS.Models;
using System.Drawing;
using SuperPOS.Utils; // 🔴 BackupManager එක කෝල් කරන්න මේක ඕනේ

namespace SuperPOS.Views
{
    public partial class SettingsWindow : Window
    {
        private PosDbContext db = new PosDbContext();
        private string configFilePath = "server_config.txt";

        public SettingsWindow()
        {
            InitializeComponent();
            LoadInstalledPrinters();
            LoadCurrentSettings();
        }

        private void NetworkRole_Changed(object sender, RoutedEventArgs e)
        {
            if (panelIP != null)
            {
                if (rbClientPC.IsChecked == true)
                    panelIP.Visibility = Visibility.Visible;
                else
                    panelIP.Visibility = Visibility.Collapsed;
            }
        }

        private void LoadInstalledPrinters()
        {
            foreach (string printer in PrinterSettings.InstalledPrinters)
            {
                cmbBillPrinter.Items.Add(printer);
                cmbBarcodePrinter.Items.Add(printer);
            }
        }

        private void LoadCurrentSettings()
        {
            if (File.Exists(configFilePath))
            {
                string savedIP = File.ReadAllText(configFilePath).Trim();

                if (savedIP == "(localdb)\\mssqllocaldb" || string.IsNullOrEmpty(savedIP))
                {
                    rbMainPC.IsChecked = true;
                }
                else
                {
                    rbClientPC.IsChecked = true;
                    txtServerIP.Text = savedIP;
                }
            }

            try
            {
                var setting = db.ShopSettings.FirstOrDefault(s => s.ID == 1);
                if (setting != null)
                {
                    txtGreeting.Text = setting.GreetingMessage;

                    if (!string.IsNullOrEmpty(setting.DefaultPrinterName) && cmbBillPrinter.Items.Contains(setting.DefaultPrinterName))
                        cmbBillPrinter.SelectedItem = setting.DefaultPrinterName;

                    if (!string.IsNullOrEmpty(setting.BarcodePrinterName) && cmbBarcodePrinter.Items.Contains(setting.BarcodePrinterName))
                        cmbBarcodePrinter.SelectedItem = setting.BarcodePrinterName;

                    if (setting.PaperSizeMM == 80) rb80mm.IsChecked = true;
                    else rb58mm.IsChecked = true;
                }
            }
            catch (Exception)
            {
                // DB Not Created
            }
        }

        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                string ipToSave = rbMainPC.IsChecked == true ? "(localdb)\\mssqllocaldb" : txtServerIP.Text.Trim();
                File.WriteAllText(configFilePath, ipToSave);

                var setting = db.ShopSettings.FirstOrDefault(s => s.ID == 1);
                if (setting == null)
                {
                    setting = new ShopSetting { ID = 1 };
                    db.ShopSettings.Add(setting);
                }

                setting.DefaultPrinterName = cmbBillPrinter.SelectedItem?.ToString() ?? "";
                setting.BarcodePrinterName = cmbBarcodePrinter.SelectedItem?.ToString() ?? "";
                setting.PaperSizeMM = rb80mm.IsChecked == true ? 80 : 58;
                setting.GreetingMessage = txtGreeting.Text;

                db.SaveChanges();
                MessageBox.Show("Settings Saved Successfully!\n(If you changed the Network Role, please restart the application)", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error saving settings: " + ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnTestPrint_Click(object sender, RoutedEventArgs e)
        {
            TestPrint(cmbBillPrinter.SelectedItem?.ToString(), "BILL PRINTER TEST");
            TestPrint(cmbBarcodePrinter.SelectedItem?.ToString(), "BARCODE PRINTER TEST");
        }

        private void TestPrint(string printerName, string testText)
        {
            if (string.IsNullOrEmpty(printerName)) return;

            try
            {
                PrintDocument printDoc = new PrintDocument();
                printDoc.PrinterSettings.PrinterName = printerName;
                printDoc.PrintPage += (s, ev) =>
                {
                    Font font = new Font("Courier New", 12, System.Drawing.FontStyle.Bold);
                    ev.Graphics.DrawString($"--- {testText} OK ---", font, Brushes.Black, 10, 10);
                };
                printDoc.Print();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error testing printer '{printerName}': " + ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void txtScannerTest_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                string scannedCode = txtScannerTest.Text.Trim();
                if (!string.IsNullOrEmpty(scannedCode))
                {
                    lblScannerResult.Text = $"✅ Scanned: {scannedCode}";
                    lblScannerResult.Foreground = System.Windows.Media.Brushes.Green;
                    txtScannerTest.Clear();
                }
            }
        }

        // 🔴 අලුතින් එකතු කළ Manual Backup කේතය
        private void BtnBackupNow_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                string path = BackupManager.PerformBackup();
                MessageBox.Show($"Database Backup Successful!\nSaved at: {path}", "Backup Success", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Backup failed. Ensure you are on the Main Server PC and the D: Drive exists.\nDetails: " + ex.Message, "Backup Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}