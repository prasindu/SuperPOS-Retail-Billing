using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using SuperPOS.Data;
using SuperPOS.Models;

namespace SuperPOS.Views
{
    public partial class UserManagementWindow : Window
    {
        private PosDbContext db = new PosDbContext();
        private User selectedUser = null;

        public UserManagementWindow()
        {
            InitializeComponent();
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            if (AppState.CurrentUser == null || AppState.CurrentUser.Role != "Admin")
            {
                MessageBox.Show("Access Denied! Only Administrators can manage users.", "Security Alert", MessageBoxButton.OK, MessageBoxImage.Stop);
                this.Close();
                return;
            }

            LoadUsers();
        }

        private void LoadUsers()
        {
            dgUsers.ItemsSource = db.Users.ToList();
        }

        // 🔴 1. Save / Update කිරීම (`PasswordHash` වලට ගැලපෙන විදිහට වෙනස් කළා)
        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            string username = txtUsername.Text.Trim();
            string password = txtPassword.Text.Trim(); // UI එකේ තියෙන Text එක ගන්නවා
            string role = (cmbRole.SelectedItem as ComboBoxItem)?.Content.ToString();

            if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
            {
                MessageBox.Show("Username and Password are required!", "Validation Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                if (selectedUser == null)
                {
                    // அලුත් User කෙනෙක් නම්
                    if (db.Users.Any(u => u.Username.ToLower() == username.ToLower()))
                    {
                        MessageBox.Show("This username already exists. Please choose another.", "Warning", MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }

                    User newUser = new User
                    {
                        Username = username,
                        PasswordHash = password, // 🔴 මෙතන PasswordHash ලෙස වෙනස් කළා
                        Role = role,
                        PinNumber = "1234" // Default PIN එකක් දානවා (කැමති නම් UI එකෙන් ගන්නත් පුළුවන්)
                    };
                    db.Users.Add(newUser);
                    MessageBox.Show("New user added successfully!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                else
                {
                    // ඉන්න User කෙනෙක්ව Update කරනවා නම්
                    selectedUser.Username = username;
                    selectedUser.PasswordHash = password; // 🔴 මෙතන PasswordHash ලෙස වෙනස් කළා
                    selectedUser.Role = role;

                    db.Users.Update(selectedUser);
                    MessageBox.Show("User updated successfully!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
                }

                db.SaveChanges();
                ClearForm();
                LoadUsers();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error saving user: " + ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // 🔴 2. DataGrid එකෙන් තෝරද්දී Form එකට Data ලෝඩ් වීම
        private void dgUsers_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (dgUsers.SelectedItem is User user)
            {
                selectedUser = user;
                txtUsername.Text = user.Username;
                txtPassword.Text = user.PasswordHash; // 🔴 මෙතන PasswordHash ලෙස වෙනස් කළා

                if (user.Role == "Admin") cmbRole.SelectedIndex = 1;
                else cmbRole.SelectedIndex = 0;
            }
        }

        // 🔴 3. Delete කිරීම
        private void BtnDelete_Click(object sender, RoutedEventArgs e)
        {
            User userToDelete = (sender as Button).DataContext as User;

            if (userToDelete != null)
            {
                if (userToDelete.UserID == AppState.CurrentUser.UserID)
                {
                    MessageBox.Show("You cannot delete your own account while logged in!", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                if (MessageBox.Show($"Are you sure you want to delete user '{userToDelete.Username}'?", "Confirm Delete", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
                {
                    try
                    {
                        db.Users.Remove(userToDelete);
                        db.SaveChanges();
                        MessageBox.Show("User deleted successfully!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
                        ClearForm();
                        LoadUsers();
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("Cannot delete this user. They might have sales records tied to their account.\nDetails: " + ex.Message, "Delete Error", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
            }
        }

        private void BtnClear_Click(object sender, RoutedEventArgs e)
        {
            ClearForm();
        }

        private void ClearForm()
        {
            selectedUser = null;
            txtUsername.Clear();
            txtPassword.Clear();
            cmbRole.SelectedIndex = 0;
            dgUsers.SelectedItem = null;
        }
    }
}