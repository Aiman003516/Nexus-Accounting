using System.Windows;
using AccountingSoftware.Views;
using QuestPDF.Infrastructure; // Required for QuestPDF

namespace AccountingSoftware
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();

            // This line is critical for the PDF library to work
            QuestPDF.Settings.License = LicenseType.Community;
        }

        private void BtnDashboard_Click(object sender, RoutedEventArgs e)
        {
        }

        private void BtnChartOfAccounts_Click(object sender, RoutedEventArgs e)
        {
            MainFrame.Navigate(new ChartOfAccountsView());
        }

        private void BtnJournalEntries_Click(object sender, RoutedEventArgs e)
        {
            MainFrame.Navigate(new JournalEntryView());
        }

        private void BtnGeneralLedger_Click(object sender, RoutedEventArgs e)
        {
            MainFrame.Navigate(new GeneralLedgerView());
        }

        private void BtnIncomeStatement_Click(object sender, RoutedEventArgs e)
        {
            MainFrame.Navigate(new IncomeStatementView());
        }

        private void BtnBalanceSheet_Click(object sender, RoutedEventArgs e)
        {
            MainFrame.Navigate(new BalanceSheetView());
        }
    }
}