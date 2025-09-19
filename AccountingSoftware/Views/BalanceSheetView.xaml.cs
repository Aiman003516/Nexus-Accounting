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
    public partial class BalanceSheetView : UserControl
    {
        private readonly DatabaseService dbService;
        private List<Account> reportData = new List<Account>();
        private DateTime reportAsOfDate;

        public BalanceSheetView()
        {
            InitializeComponent();
            dbService = new DatabaseService();
            AsOfDatePicker.SelectedDate = DateTime.Today;
        }

        private void BtnRunReport_Click(object sender, RoutedEventArgs e)
        {
            if (!AsOfDatePicker.SelectedDate.HasValue)
            {
                MessageBox.Show("Please select an 'As of' date.", "Input Required");
                return;
            }
            reportAsOfDate = AsOfDatePicker.SelectedDate.Value;

            try
            {
                reportData = dbService.GetBalanceSheetAccounts(reportAsOfDate);
                GenerateReportVisuals();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Failed to generate report: " + ex.Message, "Error");
            }
        }

        private void GenerateReportVisuals()
        {
            AssetsPanel.Children.Clear();
            LiabilitiesAndEquityPanel.Children.Clear();

            var assets = reportData.Where(acc => acc.AccountType == "Asset").ToList();
            var liabilities = reportData.Where(acc => acc.AccountType == "Liability").ToList();
            var equity = reportData.Where(acc => acc.AccountType == "Equity").ToList();

            decimal totalAssets = assets.Sum(acc => acc.Balance);
            decimal totalLiabilities = liabilities.Sum(acc => acc.Balance);
            decimal totalEquity = equity.Sum(acc => acc.Balance);
            decimal totalLiabilitiesAndEquity = totalLiabilities + totalEquity;

            // --- ASSETS ---
            AddSectionToPanel(AssetsPanel, "Assets", assets);
            AddTotalToPanel(AssetsPanel, "Total Assets", totalAssets);

            // --- LIABILITIES ---
            AddSectionToPanel(LiabilitiesAndEquityPanel, "Liabilities", liabilities);
            AddTotalToPanel(LiabilitiesAndEquityPanel, "Total Liabilities", totalLiabilities, false);

            // --- EQUITY ---
            AddSectionToPanel(LiabilitiesAndEquityPanel, "Equity", equity, 20);
            AddTotalToPanel(LiabilitiesAndEquityPanel, "Total Equity", totalEquity, false);

            // --- TOTAL LIABILITIES & EQUITY ---
            LiabilitiesAndEquityPanel.Children.Add(new Separator { Margin = new Thickness(0, 5, 0, 5) });
            AddTotalToPanel(LiabilitiesAndEquityPanel, "Total Liabilities and Equity", totalLiabilitiesAndEquity);
        }

        private void AddSectionToPanel(Panel panel, string title, List<Account> accounts, double topMargin = 0)
        {
            panel.Children.Add(new TextBlock { Text = title, FontSize = 16, FontWeight = FontWeights.Bold, Margin = new Thickness(0, topMargin, 0, 5) });
            foreach (var account in accounts)
            {
                var grid = new Grid();
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                var name = new TextBlock { Text = $"    {account.AccountName}" };
                var balance = new TextBlock { Text = account.Balance.ToString("C") };
                Grid.SetColumn(name, 0);
                Grid.SetColumn(balance, 1);
                grid.Children.Add(name);
                grid.Children.Add(balance);
                panel.Children.Add(grid);
            }
        }

        private void AddTotalToPanel(Panel panel, string title, decimal total, bool isGrandTotal = true)
        {
            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var name = new TextBlock { Text = title, FontWeight = FontWeights.Bold };
            var balance = new TextBlock { Text = total.ToString("C"), FontWeight = FontWeights.Bold };
            if (isGrandTotal)
            {
                name.FontSize = 14;
                balance.FontSize = 14;
                panel.Children.Add(new Separator { Margin = new Thickness(0, 5, 0, 5) });
            }
            Grid.SetColumn(name, 0);
            Grid.SetColumn(balance, 1);
            grid.Children.Add(name);
            grid.Children.Add(balance);
            panel.Children.Add(grid);
        }

        private void BtnExportExcel_Click(object sender, RoutedEventArgs e)
        {
            if (!reportData.Any()) { MessageBox.Show("Please run a report first.", "No Data"); return; }

            var saveFileDialog = new SaveFileDialog { Filter = "Excel Workbook|*.xlsx", Title = "Save Balance Sheet" };
            if (saveFileDialog.ShowDialog() == true)
            {
                try
                {
                    using (var workbook = new XLWorkbook())
                    {
                        var worksheet = workbook.Worksheets.Add("Balance Sheet");

                        worksheet.Cell("A1").Value = "Balance Sheet";
                        worksheet.Cell("A2").Value = $"As of {reportAsOfDate:d}";
                        worksheet.Range("A1:B1").Merge().Style.Font.Bold = true;
                        worksheet.Range("A1:B1").Style.Font.FontSize = 16;

                        worksheet.Cell("D1").Value = "Liabilities and Equity";
                        worksheet.Range("D1:E1").Merge().Style.Font.Bold = true;
                        worksheet.Range("D1:E1").Style.Font.FontSize = 16;

                        int currentRow = 4;

                        var assets = reportData.Where(acc => acc.AccountType == "Asset").ToList();
                        var liabilities = reportData.Where(acc => acc.AccountType == "Liability").ToList();
                        var equity = reportData.Where(acc => acc.AccountType == "Equity").ToList();

                        worksheet.Cell(currentRow, 1).Value = "Assets";
                        worksheet.Cell(currentRow, 1).Style.Font.Bold = true;
                        foreach (var acc in assets) { worksheet.Cell(++currentRow, 1).Value = $"    {acc.AccountName}"; worksheet.Cell(currentRow, 2).Value = acc.Balance; }
                        currentRow++;
                        worksheet.Cell(currentRow, 1).Value = "Total Assets";
                        worksheet.Cell(currentRow, 2).Value = assets.Sum(a => a.Balance);
                        worksheet.Range(currentRow, 1, currentRow, 2).Style.Font.Bold = true;

                        currentRow = 4;
                        worksheet.Cell(currentRow, 4).Value = "Liabilities";
                        worksheet.Cell(currentRow, 4).Style.Font.Bold = true;
                        foreach (var acc in liabilities) { worksheet.Cell(++currentRow, 4).Value = $"    {acc.AccountName}"; worksheet.Cell(currentRow, 5).Value = acc.Balance; }
                        currentRow++;
                        worksheet.Cell(currentRow, 4).Value = "Total Liabilities";
                        worksheet.Cell(currentRow, 5).Value = liabilities.Sum(l => l.Balance);
                        worksheet.Range(currentRow, 4, currentRow, 5).Style.Font.Bold = true;

                        currentRow += 2;
                        worksheet.Cell(currentRow, 4).Value = "Equity";
                        worksheet.Cell(currentRow, 4).Style.Font.Bold = true;
                        foreach (var acc in equity) { worksheet.Cell(++currentRow, 4).Value = $"    {acc.AccountName}"; worksheet.Cell(currentRow, 5).Value = acc.Balance; }
                        currentRow++;
                        worksheet.Cell(currentRow, 4).Value = "Total Equity";
                        worksheet.Cell(currentRow, 5).Value = equity.Sum(eq => eq.Balance);
                        worksheet.Range(currentRow, 4, currentRow, 5).Style.Font.Bold = true;

                        currentRow++;
                        worksheet.Cell(currentRow, 4).Value = "Total Liabilities and Equity";
                        worksheet.Cell(currentRow, 5).Value = liabilities.Sum(l => l.Balance) + equity.Sum(eq => eq.Balance);
                        worksheet.Range(currentRow, 4, currentRow, 5).Style.Font.Bold = true;

                        worksheet.Column(2).Style.NumberFormat.Format = "$ #,##0.00";
                        worksheet.Column(5).Style.NumberFormat.Format = "$ #,##0.00";
                        worksheet.Columns("A,B,D,E").AdjustToContents();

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
            var saveFileDialog = new SaveFileDialog { Filter = "PDF Document|*.pdf", Title = "Save Balance Sheet" };

            if (saveFileDialog.ShowDialog() == true)
            {
                try
                {
                    var assets = reportData.Where(acc => acc.AccountType == "Asset").ToList();
                    var liabilities = reportData.Where(acc => acc.AccountType == "Liability").ToList();
                    var equity = reportData.Where(acc => acc.AccountType == "Equity").ToList();

                    Document.Create(container =>
                    {
                        container.Page(page =>
                        {
                            page.Margin(50);
                            page.Header().Column(col => { col.Item().Text("Balance Sheet").SemiBold().FontSize(20); col.Item().Text($"As of {reportAsOfDate:d}"); });

                            // FIX: Use the newer Row/Column layout to avoid the obsolete warning
                            page.Content().Row(row =>
                            {
                                // Assets Column
                                row.RelativeItem().Column(col => {
                                    col.Item().Text("Assets").Bold().FontSize(14);
                                    foreach (var acc in assets) { col.Item().Row(r => { r.RelativeItem().Text($"  {acc.AccountName}"); r.ConstantItem(100).AlignRight().Text(acc.Balance.ToString("N2")); }); }
                                    col.Item().PaddingTop(5).LineHorizontal(1);
                                    col.Item().Row(r => { r.RelativeItem().Text("Total Assets").Bold(); r.ConstantItem(100).AlignRight().Text(assets.Sum(a => a.Balance).ToString("N2")).Bold(); });
                                });

                                // Gutter
                                row.ConstantItem(20);

                                // Liabilities and Equity Column
                                row.RelativeItem().Column(col => {
                                    col.Item().Text("Liabilities").Bold().FontSize(14);
                                    foreach (var acc in liabilities) { col.Item().Row(r => { r.RelativeItem().Text($"  {acc.AccountName}"); r.ConstantItem(100).AlignRight().Text(acc.Balance.ToString("N2")); }); }
                                    col.Item().Row(r => { r.RelativeItem().Text("Total Liabilities").Bold(); r.ConstantItem(100).AlignRight().Text(liabilities.Sum(l => l.Balance).ToString("N2")).Bold(); });

                                    col.Item().PaddingTop(15).Text("Equity").Bold().FontSize(14);
                                    foreach (var acc in equity) { col.Item().Row(r => { r.RelativeItem().Text($"  {acc.AccountName}"); r.ConstantItem(100).AlignRight().Text(acc.Balance.ToString("N2")); }); }
                                    col.Item().Row(r => { r.RelativeItem().Text("Total Equity").Bold(); r.ConstantItem(100).AlignRight().Text(equity.Sum(eq => eq.Balance).ToString("N2")).Bold(); });

                                    col.Item().PaddingTop(5).LineHorizontal(1);
                                    col.Item().Row(r => { r.RelativeItem().Text("Total Liabilities & Equity").Bold(); r.ConstantItem(100).AlignRight().Text((liabilities.Sum(l => l.Balance) + equity.Sum(eq => eq.Balance)).ToString("N2")).Bold(); });
                                });
                            });

                            // FIX: Use the correct syntax for PageNumber
                            page.Footer().AlignCenter().Text(text => { text.Span("Page "); text.CurrentPageNumber(); });
                        });
                    }).GeneratePdf(saveFileDialog.FileName);
                    MessageBox.Show("PDF saved successfully!", "Success");
                }
                catch (Exception ex) { MessageBox.Show("Failed to save PDF: " + ex.Message, "Error"); }
            }
        }
    }
}