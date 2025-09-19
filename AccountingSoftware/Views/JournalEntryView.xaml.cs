using AccountingSoftware.Models;
using AccountingSoftware.Services;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace AccountingSoftware.Views
{
    // A helper class for displaying journal lines in the DataGrid
    public class JournalLineDisplay : INotifyPropertyChanged
    {
        public int? AccountId { get; set; }
        private string _accountNumber;
        public string AccountNumber
        {
            get => _accountNumber;
            set { _accountNumber = value; OnPropertyChanged(nameof(AccountNumber)); }
        }

        private string _accountName;
        public string AccountName
        {
            get => _accountName;
            set { _accountName = value; OnPropertyChanged(nameof(AccountName)); }
        }

        private decimal? _debit;
        public decimal? Debit
        {
            get => _debit;
            set { _debit = value; OnPropertyChanged(nameof(Debit)); if (value.HasValue) Credit = null; }
        }

        private decimal? _credit;
        public decimal? Credit
        {
            get => _credit;
            set { _credit = value; OnPropertyChanged(nameof(Credit)); if (value.HasValue) Debit = null; }
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }

    public partial class JournalEntryView : UserControl
    {
        private readonly DatabaseService dbService;
        private readonly ObservableCollection<JournalLineDisplay> journalLines;

        public JournalEntryView()
        {
            InitializeComponent();
            dbService = new DatabaseService();
            journalLines = new ObservableCollection<JournalLineDisplay>();
            JournalLinesDataGrid.ItemsSource = journalLines;
            InitializeNewEntry();
        }

        private void InitializeNewEntry()
        {
            DpEntryDate.SelectedDate = DateTime.Today;
            TxtDescription.Clear();
            journalLines.Clear();
            UpdateTotals();
        }

        private void UpdateTotals()
        {
            decimal totalDebit = journalLines.Sum(line => line.Debit ?? 0);
            decimal totalCredit = journalLines.Sum(line => line.Credit ?? 0);

            TotalDebitTextBlock.Text = totalDebit.ToString("C", CultureInfo.CurrentCulture);
            TotalCreditTextBlock.Text = totalCredit.ToString("C", CultureInfo.CurrentCulture);
        }

        private void JournalLinesDataGrid_CellEditEnding(object sender, DataGridCellEditEndingEventArgs e)
        {
            if (e.EditAction == DataGridEditAction.Commit)
            {
                var editedLine = e.Row.Item as JournalLineDisplay;
                if (editedLine == null) return;

                var column = e.Column as DataGridBoundColumn;
                if (column != null)
                {
                    string header = column.Header.ToString();
                    var textBox = e.EditingElement as TextBox;
                    string newValue = textBox.Text;

                    if (header == "Account #")
                    {
                        var account = dbService.GetAccountByNumber(newValue);
                        if (account != null)
                        {
                            editedLine.AccountName = account.AccountName;
                            editedLine.AccountId = account.AccountId;
                        }
                        else
                        {
                            editedLine.AccountName = "Not Found";
                            editedLine.AccountId = null;
                        }
                    }
                    else if (header == "Debit" || header == "Credit")
                    {
                        Dispatcher.BeginInvoke(new Action(() => UpdateTotals()), System.Windows.Threading.DispatcherPriority.Background);
                    }
                }
            }
        }

        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {

                JournalLinesDataGrid.CommitEdit(DataGridEditingUnit.Row, true);

            // --- Validation ---
            if (!DpEntryDate.SelectedDate.HasValue || string.IsNullOrWhiteSpace(TxtDescription.Text))
            {
                MessageBox.Show("Please enter a date and description.", "Validation Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            decimal totalDebit = journalLines.Sum(line => line.Debit ?? 0);
            decimal totalCredit = journalLines.Sum(line => line.Credit ?? 0);

            if (totalDebit != totalCredit || totalDebit == 0)
            {
                MessageBox.Show("Debits must equal credits and totals cannot be zero.", "Validation Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (journalLines.Any(line => line.AccountId == null))
            {
                MessageBox.Show("One or more account numbers are invalid. Please correct them.", "Validation Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // --- Create Journal Entry Object ---
            var newEntry = new JournalEntry
            {
                EntryDate = DpEntryDate.SelectedDate.Value,
                Description = TxtDescription.Text,
            };

            foreach (var line in journalLines)
            {
                if (line.Debit.HasValue && line.Debit.Value > 0)
                {
                    newEntry.Lines.Add(new JournalEntryLine { AccountId = line.AccountId.Value, EntryType = "Debit", Amount = line.Debit.Value });
                }
                else if (line.Credit.HasValue && line.Credit.Value > 0)
                {
                    newEntry.Lines.Add(new JournalEntryLine { AccountId = line.AccountId.Value, EntryType = "Credit", Amount = line.Credit.Value });
                }
            }

            // --- Save to Database ---
            try
            {
                dbService.SaveJournalEntry(newEntry);
                MessageBox.Show("Journal entry saved successfully!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
                InitializeNewEntry(); // Clear form for next entry
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to save journal entry: {ex.Message}", "Database Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            InitializeNewEntry();
        }
    }
}