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
using System.Windows.Media;

namespace AccountingSoftware.Views
{
    public partial class IncomeStatementView : UserControl
    {
        private readonly DatabaseService dbService;
        private List<Account> reportData = new List<Account>();
        private DateTime reportStartDate;
        private DateTime reportEndDate;

        public IncomeStatementView()
        {
            InitializeComponent();
            dbService = new DatabaseService();
            StartDatePicker.SelectedDate = new DateTime(DateTime.Today.Year, 1, 1);
            EndDatePicker.SelectedDate = DateTime.Today;
        }

        private void BtnRunReport_Click(object sender, RoutedEventArgs e)
        {
            if (!StartDatePicker.SelectedDate.HasValue || !EndDatePicker.SelectedDate.HasValue)
            {
                MessageBox.Show("Please select a valid date range.", "Input Required");
                return;
            }

            reportStartDate = StartDatePicker.SelectedDate.Value;
            reportEndDate = EndDatePicker.SelectedDate.Value;

            try
            {
                reportData = dbService.GetIncomeStatementAccounts(reportStartDate, reportEndDate);
                GenerateReportVisuals();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Failed to generate report: " + ex.Message, "Error");
            }
        }

        private void GenerateReportVisuals()
        {
            ReportContentPanel.Children.Clear();

            var revenues = reportData.Where(acc => acc.AccountType == "Revenue").ToList();
            var expenses = reportData.Where(acc => acc.AccountType == "Expense").ToList();

            decimal totalRevenue = revenues.Sum(acc => acc.Balance);
            decimal totalExpenses = expenses.Sum(acc => acc.Balance);
            decimal netIncome = totalRevenue - totalExpenses;

            // --- REVENUE SECTION ---
            var revenueHeader = new TextBlock { Text = "Revenues", FontSize = 16, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 0, 5) };
            ReportContentPanel.Children.Add(revenueHeader);

            foreach (var account in revenues)
            {
                var grid = new Grid();
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                var name = new TextBlock { Text = $"    {account.AccountName}" };
                var balance = new TextBlock { Text = account.Balance.ToString("C") };

                // FIX: Use the full name for the property
                name.HorizontalAlignment = System.Windows.HorizontalAlignment.Left;
                balance.HorizontalAlignment = System.Windows.HorizontalAlignment.Right;

                Grid.SetColumn(name, 0);
                Grid.SetColumn(balance, 1);
                grid.Children.Add(name);
                grid.Children.Add(balance);
                ReportContentPanel.Children.Add(grid);
            }
            var totalRevenueLabel = new TextBlock { Text = "Total Revenue", FontWeight = FontWeights.Bold, Margin = new Thickness(0, 5, 120, 0) };
            totalRevenueLabel.HorizontalAlignment = System.Windows.HorizontalAlignment.Right;

            var totalRevenueValue = new TextBlock { Text = totalRevenue.ToString("C"), FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 0, 5) };
            totalRevenueValue.HorizontalAlignment = System.Windows.HorizontalAlignment.Right;

            ReportContentPanel.Children.Add(totalRevenueLabel);
            ReportContentPanel.Children.Add(totalRevenueValue);

            // --- EXPENSE SECTION ---
            var expenseHeader = new TextBlock { Text = "Expenses", FontSize = 16, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 20, 0, 5) };
            ReportContentPanel.Children.Add(expenseHeader);

            foreach (var account in expenses)
            {
                var grid = new Grid();
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                var name = new TextBlock { Text = $"    {account.AccountName}" };
                var balance = new TextBlock { Text = account.Balance.ToString("C") };

                name.HorizontalAlignment = System.Windows.HorizontalAlignment.Left;
                balance.HorizontalAlignment = System.Windows.HorizontalAlignment.Right;

                Grid.SetColumn(name, 0);
                Grid.SetColumn(balance, 1);
                grid.Children.Add(name);
                grid.Children.Add(balance);
                ReportContentPanel.Children.Add(grid);
            }
            var totalExpensesLabel = new TextBlock { Text = "Total Expenses", FontWeight = FontWeights.Bold, Margin = new Thickness(0, 5, 120, 0) };
            totalExpensesLabel.HorizontalAlignment = System.Windows.HorizontalAlignment.Right;

            var totalExpensesValue = new TextBlock { Text = totalExpenses.ToString("C"), FontWeight = FontWeights.Bold };
            totalExpensesValue.HorizontalAlignment = System.Windows.HorizontalAlignment.Right;

            ReportContentPanel.Children.Add(totalExpensesLabel);
            ReportContentPanel.Children.Add(totalExpensesValue);

            // --- NET INCOME SECTION ---
            ReportContentPanel.Children.Add(new Separator { Margin = new Thickness(0, 20, 0, 20) });
            var netIncomeGrid = new Grid();
            netIncomeGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            netIncomeGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var netIncomeLabel = new TextBlock { Text = "Net Income", FontSize = 16, FontWeight = FontWeights.Bold };
            var netIncomeValue = new TextBlock { Text = netIncome.ToString("C"), FontSize = 16, FontWeight = FontWeights.Bold };

            netIncomeLabel.HorizontalAlignment = System.Windows.HorizontalAlignment.Left;
            netIncomeValue.HorizontalAlignment = System.Windows.HorizontalAlignment.Right;

            Grid.SetColumn(netIncomeLabel, 0);
            Grid.SetColumn(netIncomeValue, 1);
            netIncomeGrid.Children.Add(netIncomeLabel);
            netIncomeGrid.Children.Add(netIncomeValue);
            ReportContentPanel.Children.Add(netIncomeGrid);
        }

        private void BtnExportExcel_Click(object sender, RoutedEventArgs e)
        {
            if (!reportData.Any()) { MessageBox.Show("Please run a report first.", "No Data"); return; }
            var saveFileDialog = new SaveFileDialog { Filter = "Excel Workbook|*.xlsx", Title = "Save Income Statement" };
            if (saveFileDialog.ShowDialog() == true)
            {
                try
                {
                    using (var workbook = new XLWorkbook())
                    {
                        var worksheet = workbook.Worksheets.Add("Income Statement");
                        worksheet.Cell("A1").Value = "Income Statement";
                        worksheet.Cell("A2").Value = $"For the period from {reportStartDate:d} to {reportEndDate:d}";
                        worksheet.Range("A1:B1").Merge().Style.Font.Bold = true;
                        worksheet.Range("A1:B1").Style.Font.FontSize = 16;
                        int currentRow = 4;
                        var revenues = reportData.Where(acc => acc.AccountType == "Revenue").ToList();
                        var expenses = reportData.Where(acc => acc.AccountType == "Expense").ToList();
                        worksheet.Cell(currentRow, 1).Value = "Revenues";
                        worksheet.Cell(currentRow, 1).Style.Font.Bold = true;
                        currentRow++;
                        foreach (var acc in revenues) { worksheet.Cell(currentRow, 1).Value = $"    {acc.AccountName}"; worksheet.Cell(currentRow, 2).Value = acc.Balance; currentRow++; }
                        worksheet.Cell(currentRow, 1).Value = "Total Revenue";
                        worksheet.Cell(currentRow, 1).Style.Font.Bold = true;
                        worksheet.Cell(currentRow, 2).Value = revenues.Sum(r => r.Balance);
                        worksheet.Cell(currentRow, 2).Style.Font.Bold = true;
                        currentRow += 2;
                        worksheet.Cell(currentRow, 1).Value = "Expenses";
                        worksheet.Cell(currentRow, 1).Style.Font.Bold = true;
                        currentRow++;
                        foreach (var acc in expenses) { worksheet.Cell(currentRow, 1).Value = $"    {acc.AccountName}"; worksheet.Cell(currentRow, 2).Value = acc.Balance; currentRow++; }
                        worksheet.Cell(currentRow, 1).Value = "Total Expenses";
                        worksheet.Cell(currentRow, 1).Style.Font.Bold = true;
                        worksheet.Cell(currentRow, 2).Value = expenses.Sum(ex => ex.Balance);
                        worksheet.Cell(currentRow, 2).Style.Font.Bold = true;
                        currentRow += 2;
                        worksheet.Cell(currentRow, 1).Value = "Net Income";
                        worksheet.Cell(currentRow, 1).Style.Font.Bold = true;
                        worksheet.Cell(currentRow, 1).Style.Font.FontSize = 14;
                        worksheet.Cell(currentRow, 2).Value = revenues.Sum(r => r.Balance) - expenses.Sum(ex => ex.Balance);
                        worksheet.Cell(currentRow, 2).Style.Font.Bold = true;
                        worksheet.Cell(currentRow, 2).Style.Font.FontSize = 14;
                        worksheet.Column(2).Style.NumberFormat.Format = "$ #,##0.00";
                        worksheet.Columns().AdjustToContents();
                        workbook.SaveAs(saveFileDialog.FileName);
                    }
                    MessageBox.Show("Export successful!", "Success");
                }
                catch (Exception ex) { MessageBox.Show("Failed to export to Excel: " + ex.Message, "Error"); }
            }
        }

        private void BtnSavePdf_Click(object sender, RoutedEventArgs e)
        {
            if (!reportData.Any()) { MessageBox.Show("Please run a report first.", "No Data"); return; }
            var saveFileDialog = new SaveFileDialog { Filter = "PDF Document|*.pdf", Title = "Save Income Statement" };
            if (saveFileDialog.ShowDialog() == true)
            {
                try
                {
                    var revenues = reportData.Where(acc => acc.AccountType == "Revenue").ToList();
                    var expenses = reportData.Where(acc => acc.AccountType == "Expense").ToList();
                    var totalRevenue = revenues.Sum(r => r.Balance);
                    var totalExpenses = expenses.Sum(ex => ex.Balance);
                    var netIncome = totalRevenue - totalExpenses;

                    Document.Create(container =>
                    {
                        container.Page(page =>
                        {
                            page.Margin(50);
                            page.Header().Column(col => { col.Item().Text("Income Statement").SemiBold().FontSize(20); col.Item().Text($"For the period from {reportStartDate:d} to {reportEndDate:d}"); });
                            page.Content().Column(col =>
                            {
                                col.Item().PaddingTop(20).Text("Revenues").Bold();
                                foreach (var acc in revenues) { col.Item().Row(row => { row.RelativeItem().Text($"    {acc.AccountName}"); row.ConstantItem(100).AlignRight().Text(acc.Balance.ToString("N2")); }); }
                                col.Item().Row(row => { row.RelativeItem().AlignRight().Text("Total Revenue").Bold(); row.ConstantItem(100).AlignRight().Text(totalRevenue.ToString("N2")).Bold(); });
                                col.Item().PaddingTop(20).Text("Expenses").Bold();
                                foreach (var acc in expenses) { col.Item().Row(row => { row.RelativeItem().Text($"    {acc.AccountName}"); row.ConstantItem(100).AlignRight().Text(acc.Balance.ToString("N2")); }); }
                                col.Item().Row(row => { row.RelativeItem().AlignRight().Text("Total Expenses").Bold(); row.ConstantItem(100).AlignRight().Text(totalExpenses.ToString("N2")).Bold(); });
                                col.Item().PaddingTop(20).LineHorizontal(1).LineColor(QuestPDF.Helpers.Colors.Grey.Lighten2);
                                col.Item().PaddingTop(5).Row(row => { row.RelativeItem().Text("Net Income").Bold().FontSize(14); row.ConstantItem(100).AlignRight().Text(netIncome.ToString("N2")).Bold().FontSize(14); });
                            });
                            page.Footer().AlignCenter().Text(x => { x.Span("Page "); x.CurrentPageNumber(); });
                        });
                    }).GeneratePdf(saveFileDialog.FileName);
                    MessageBox.Show("PDF saved successfully!", "Success");
                }
                catch (Exception ex) { MessageBox.Show("Failed to save PDF: " + ex.Message, "Error"); }
            }
        }
    }
}