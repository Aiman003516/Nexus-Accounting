using AccountingSoftware.Models;
using AccountingSoftware.Services;
using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;

namespace AccountingSoftware.Views
{
    public partial class ChartOfAccountsView : UserControl
    {
        private readonly DatabaseService dbService;

        public ChartOfAccountsView()
        {
            InitializeComponent();
            dbService = new DatabaseService();
            LoadAccounts();
        }

        private void LoadAccounts()
        {
            try
            {
                List<Account> accounts = dbService.GetAllAccounts();
                AccountsDataGrid.ItemsSource = accounts;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"An error occurred while loading accounts: {ex.Message}", "Database Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnAddAccount_Click(object sender, RoutedEventArgs e)
        {
            var detailWindow = new AccountDetailWindow();

            // ShowDialog() opens the window and waits until it's closed.
            // It returns true if the user clicked Save, and false if they clicked Cancel.
            if (detailWindow.ShowDialog() == true)
            {
                try
                {
                    // Get the new account from the window's public property
                    var newAccount = detailWindow.CurrentAccount;
                    dbService.AddAccount(newAccount);
                    LoadAccounts(); // Refresh the grid to show the new account
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error adding account: {ex.Message}", "Database Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void BtnEditAccount_Click(object sender, RoutedEventArgs e)
        {
            // Check if an account is selected in the grid
            if (AccountsDataGrid.SelectedItem is Account selectedAccount)
            {
                var detailWindow = new AccountDetailWindow(selectedAccount);

                if (detailWindow.ShowDialog() == true)
                {
                    try
                    {
                        var updatedAccount = detailWindow.CurrentAccount;
                        dbService.UpdateAccount(updatedAccount);
                        LoadAccounts(); // Refresh the grid to show changes
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Error updating account: {ex.Message}", "Database Error", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
            }
            else
            {
                MessageBox.Show("Please select an account to edit.", "Selection Required", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        // Add this entire new method to your ChartOfAccountsView.xaml.cs file
        private void AccountsDataGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (AccountsDataGrid.SelectedItem is Account selectedAccount)
            {
                if (selectedAccount.IsActive)
                {
                    BtnDeactivateAccount.Content = "Deactivate Selected";
                }
                else
                {
                    BtnDeactivateAccount.Content = "Reactivate Selected";
                }
            }
        }


        // Replace your old BtnDeactivateAccount_Click method with this new one
        private void BtnDeactivateAccount_Click(object sender, RoutedEventArgs e)
        {
            if (AccountsDataGrid.SelectedItem is Account selectedAccount)
            {
                bool isDeactivating = selectedAccount.IsActive;
                string action = isDeactivating ? "deactivate" : "reactivate";

                MessageBoxResult confirmResult = MessageBox.Show(
                    $"Are you sure you want to {action} the account '{selectedAccount.AccountName}'?",
                    $"Confirm {action}",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Warning);

                if (confirmResult == MessageBoxResult.Yes)
                {
                    try
                    {
                        if (isDeactivating)
                        {
                            dbService.DeleteAccount(selectedAccount.AccountId); // This method sets IsActive = 0
                        }
                        else
                        {
                            dbService.ReactivateAccount(selectedAccount.AccountId); // This sets IsActive = 1
                        }

                        LoadAccounts(); // Refresh the grid
                        MessageBox.Show($"Account {action}d successfully.", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Error {action}ing account: {ex.Message}", "Database Error", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
            }
            else
            {
                MessageBox.Show($"Please select an account to {BtnDeactivateAccount.Content}.", "Selection Required", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }
    }
}