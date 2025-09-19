using AccountingSoftware.Models;
using AccountingSoftware.Services;
using ClosedXML.Excel;
using Microsoft.Win32;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace AccountingSoftware.Views
{
    public class LedgerLineDisplay
    {
        public DateTime Date { get; set; }
        public string Description { get; set; }
        public decimal? Debit { get; set; }
        public decimal? Credit { get; set; }
        public decimal Balance { get; set; }
    }

    public partial class GeneralLedgerView : UserControl
    {
        private readonly DatabaseService dbService;
        private List<LedgerLineDisplay> currentLedgerLines = new List<LedgerLineDisplay>();
        private Account selectedAccount;

        public GeneralLedgerView()
        {
            InitializeComponent();
            dbService = new DatabaseService();
            LoadAccountsComboBox();

            StartDatePicker.SelectedDate = new DateTime(DateTime.Today.Year, 1, 1);
            EndDatePicker.SelectedDate = DateTime.Today;
        }

        private void LoadAccountsComboBox()
        {
            try
            {
                var accounts = dbService.GetAllAccounts().Where(a => a.IsActive).OrderBy(a => a.AccountNumber).ToList();
                AccountComboBox.ItemsSource = accounts;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Failed to load accounts: " + ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnRunReport_Click(object sender, RoutedEventArgs e)
        {
            if (AccountComboBox.SelectedItem is Account acc && StartDatePicker.SelectedDate.HasValue && EndDatePicker.SelectedDate.HasValue)
            {
                selectedAccount = acc;
                DateTime startDate = StartDatePicker.SelectedDate.Value;
                DateTime endDate = EndDatePicker.SelectedDate.Value;

                try
                {
                    decimal beginningBalance = dbService.GetBeginningBalance(selectedAccount.AccountId, startDate);
                    List<JournalEntry> entries = dbService.GetJournalEntriesForAccount(selectedAccount.AccountId, startDate, endDate);

                    currentLedgerLines = new List<LedgerLineDisplay>();
                    decimal runningBalance = beginningBalance;

                    currentLedgerLines.Add(new LedgerLineDisplay { Date = startDate.AddDays(-1), Description = "Beginning Balance", Balance = runningBalance });

                    foreach (var entry in entries)
                    {
                        var line = entry.Lines.First(l => l.AccountId == selectedAccount.AccountId);
                        decimal? debit = null;
                        decimal? credit = null;

                        // This logic should also be enhanced for a full system based on account type
                        if (line.EntryType.Equals("Debit", StringComparison.OrdinalIgnoreCase))
                        {
                            debit = line.Amount;
                            runningBalance += line.Amount;
                        }
                        else
                        {
                            credit = line.Amount;
                            runningBalance -= line.Amount;
                        }

                        currentLedgerLines.Add(new LedgerLineDisplay
                        {
                            Date = entry.EntryDate,
                            Description = entry.Description,
                            Debit = debit,
                            Credit = credit,
                            Balance = runningBalance
                        });
                    }
                    LedgerDataGrid.ItemsSource = currentLedgerLines;
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Failed to run report: " + ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            else
            {
                MessageBox.Show("Please select an account and a valid date range.", "Input Required", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void BtnExportExcel_Click(object sender, RoutedEventArgs e)
        {
            if (!currentLedgerLines.Any())
            {
                MessageBox.Show("There is no data to export. Please run a report first.", "No Data", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var saveFileDialog = new SaveFileDialog
            {
                Filter = "Excel Workbook|*.xlsx",
                Title = "Save General Ledger Export"
            };

            if (saveFileDialog.ShowDialog() == true)
            {
                try
                {
                    using (var workbook = new XLWorkbook())
                    {
                        var worksheet = workbook.Worksheets.Add("General Ledger");
                        worksheet.Cell("A1").Value = $"General Ledger for: {selectedAccount.AccountName}";
                        worksheet.Cell("A2").Value = $"Date Range: {StartDatePicker.SelectedDate.Value:d} to {EndDatePicker.SelectedDate.Value:d}";

                        worksheet.Cell("A4").Value = "Date";
                        worksheet.Cell("B4").Value = "Description";
                        worksheet.Cell("C4").Value = "Debit";
                        worksheet.Cell("D4").Value = "Credit";
                        worksheet.Cell("E4").Value = "Balance";
                        worksheet.Range("A4:E4").Style.Font.Bold = true;

                        worksheet.Cell("A5").InsertData(currentLedgerLines);

                        worksheet.Column("A").Style.DateFormat.Format = "yyyy-mm-dd";
                        worksheet.Columns("C:E").Style.NumberFormat.Format = "$#,##0.00";
                        worksheet.Columns().AdjustToContents();

                        workbook.SaveAs(saveFileDialog.FileName);
                    }
                    MessageBox.Show("Export successful!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Failed to export to Excel: " + ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void BtnSavePdf_Click(object sender, RoutedEventArgs e)
        {
            if (!currentLedgerLines.Any())
            {
                MessageBox.Show("There is no data to save. Please run a report first.", "No Data", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var saveFileDialog = new SaveFileDialog
            {
                Filter = "PDF Document|*.pdf",
                Title = "Save General Ledger as PDF"
            };

            if (saveFileDialog.ShowDialog() == true)
            {
                try
                {
                    Document.Create(container =>
                    {
                        container.Page(page =>
                        {
                            page.Margin(50);
                            page.Header()
                                .Text($"General Ledger: {selectedAccount.AccountName}")
                                .SemiBold().FontSize(20);

                            page.Content()
                                .Column(col =>
                                {
                                    col.Item().Text($"Date Range: {StartDatePicker.SelectedDate.Value:d} to {EndDatePicker.SelectedDate.Value:d}");
                                    col.Item().PaddingTop(20).Table(table =>
                                    {
                                        table.ColumnsDefinition(columns =>
                                        {
                                            columns.RelativeColumn();
                                            columns.RelativeColumn(3);
                                            columns.RelativeColumn();
                                            columns.RelativeColumn();
                                            columns.RelativeColumn();
                                        });

                                        table.Header(header =>
                                        {
                                            header.Cell().Text("Date");
                                            header.Cell().Text("Description");
                                            header.Cell().AlignRight().Text("Debit");
                                            header.Cell().AlignRight().Text("Credit");
                                            header.Cell().AlignRight().Text("Balance");
                                        });

                                        foreach (var item in currentLedgerLines)
                                        {
                                            table.Cell().Text(item.Date.ToString("yyyy-MM-dd"));
                                            table.Cell().Text(item.Description);
                                            table.Cell().AlignRight().Text(item.Debit?.ToString("N2"));
                                            table.Cell().AlignRight().Text(item.Credit?.ToString("N2"));
                                            table.Cell().AlignRight().Text(item.Balance.ToString("N2"));
                                        }
                                    });
                                });

                            page.Footer()
                                .AlignCenter()
                                .Text(x =>
                                {
                                    x.Span("Page ");
                                    x.CurrentPageNumber();
                                });
                        });
                    }).GeneratePdf(saveFileDialog.FileName);

                    MessageBox.Show("PDF saved successfully!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Failed to save PDF: " + ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }
    }
}