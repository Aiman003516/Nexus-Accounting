using AccountingSoftware.Models;
using System.Windows;

namespace AccountingSoftware.Views
{
    public partial class AccountDetailWindow : Window
    {
        public Account CurrentAccount { get; private set; }

        // The constructor determines if we are in "Add" or "Edit" mode.
        // If an account is passed in, we are editing it.
        // If no account is passed in (it's null), we are adding a new one.
        public AccountDetailWindow(Account accountToEdit = null)
        {
            InitializeComponent();

            if (accountToEdit != null)
            {
                // -- EDIT MODE --
                this.Title = "Edit Account";
                CurrentAccount = accountToEdit;

                // Populate form fields with existing data
                TxtAccountNumber.Text = CurrentAccount.AccountNumber;
                TxtAccountName.Text = CurrentAccount.AccountName;
                CmbAccountType.Text = CurrentAccount.AccountType;
                TxtDescription.Text = CurrentAccount.Description;
                ChkIsActive.IsChecked = CurrentAccount.IsActive;
            }
            else
            {
                // -- ADD MODE --
                this.Title = "Add New Account";
                CurrentAccount = new Account { IsActive = true }; // Default to active
            }
        }

        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            // Basic validation
            if (string.IsNullOrWhiteSpace(TxtAccountNumber.Text) || string.IsNullOrWhiteSpace(TxtAccountName.Text))
            {
                MessageBox.Show("Account Number and Account Name are required.", "Validation Error", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            // Update the CurrentAccount object with values from the form
            CurrentAccount.AccountNumber = TxtAccountNumber.Text;
            CurrentAccount.AccountName = TxtAccountName.Text;
            CurrentAccount.AccountType = CmbAccountType.Text;
            CurrentAccount.Description = TxtDescription.Text;
            CurrentAccount.IsActive = ChkIsActive.IsChecked ?? false;

            // This signals to the calling window that the user clicked Save
            this.DialogResult = true;
            this.Close();
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            this.DialogResult = false;
            this.Close();
        }
    }
}