using AccountingSoftware.Models;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;

namespace AccountingSoftware.Services
{
    public class DatabaseService
    {
        private readonly string connectionString = @"Server=AIMAN;Database=AccountingDB;Integrated Security=True;";

        // ... GetAllAccounts, AddAccount, UpdateAccount, DeleteAccount, ReactivateAccount methods are here ...
        // (No changes to the previous methods, but ensure they are present in your file)

        public List<Account> GetAllAccounts()
        {
            var accounts = new List<Account>();
            using (SqlConnection connection = new SqlConnection(connectionString))
            {
                connection.Open();
                string sql = "SELECT AccountId, AccountNumber, AccountName, AccountType, Description, Balance, ParentAccountId, IsActive FROM ChartOfAccounts";
                using (SqlCommand command = new SqlCommand(sql, connection))
                {
                    using (SqlDataReader reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            accounts.Add(new Account
                            {
                                AccountId = (int)reader["AccountId"],
                                AccountNumber = (string)reader["AccountNumber"],
                                AccountName = (string)reader["AccountName"],
                                AccountType = (string)reader["AccountType"],
                                Description = reader["Description"] != DBNull.Value ? (string)reader["Description"] : null,
                                Balance = (decimal)reader["Balance"],
                                ParentAccountId = reader["ParentAccountId"] != DBNull.Value ? (int?)reader["ParentAccountId"] : null,
                                IsActive = (bool)reader["IsActive"]
                            });
                        }
                    }
                }
            }
            return accounts;
        }

        public void AddAccount(Account account)
        {
            using (SqlConnection connection = new SqlConnection(connectionString))
            {
                connection.Open();
                string sql = @"INSERT INTO ChartOfAccounts (AccountNumber, AccountName, AccountType, Description, Balance, ParentAccountId, IsActive) VALUES (@AccountNumber, @AccountName, @AccountType, @Description, @Balance, @ParentAccountId, @IsActive)";
                using (SqlCommand command = new SqlCommand(sql, connection))
                {
                    command.Parameters.AddWithValue("@AccountNumber", account.AccountNumber);
                    command.Parameters.AddWithValue("@AccountName", account.AccountName);
                    command.Parameters.AddWithValue("@AccountType", account.AccountType);
                    command.Parameters.AddWithValue("@Description", (object)account.Description ?? DBNull.Value);
                    command.Parameters.AddWithValue("@Balance", account.Balance);
                    command.Parameters.AddWithValue("@ParentAccountId", (object)account.ParentAccountId ?? DBNull.Value);
                    command.Parameters.AddWithValue("@IsActive", account.IsActive);
                    command.ExecuteNonQuery();
                }
            }
        }

        public void UpdateAccount(Account account)
        {
            using (SqlConnection connection = new SqlConnection(connectionString))
            {
                connection.Open();
                string sql = @"UPDATE ChartOfAccounts SET AccountNumber = @AccountNumber, AccountName = @AccountName, AccountType = @AccountType, Description = @Description, Balance = @Balance, ParentAccountId = @ParentAccountId, IsActive = @IsActive WHERE AccountId = @AccountId";
                using (SqlCommand command = new SqlCommand(sql, connection))
                {
                    command.Parameters.AddWithValue("@AccountId", account.AccountId);
                    command.Parameters.AddWithValue("@AccountNumber", account.AccountNumber);
                    command.Parameters.AddWithValue("@AccountName", account.AccountName);
                    command.Parameters.AddWithValue("@AccountType", account.AccountType);
                    command.Parameters.AddWithValue("@Description", (object)account.Description ?? DBNull.Value);
                    command.Parameters.AddWithValue("@Balance", account.Balance);
                    command.Parameters.AddWithValue("@ParentAccountId", (object)account.ParentAccountId ?? DBNull.Value);
                    command.Parameters.AddWithValue("@IsActive", account.IsActive);
                    command.ExecuteNonQuery();
                }
            }
        }

        public void DeleteAccount(int accountId)
        {
            using (SqlConnection connection = new SqlConnection(connectionString))
            {
                connection.Open();
                string sql = "UPDATE ChartOfAccounts SET IsActive = 0 WHERE AccountId = @AccountId";
                using (SqlCommand command = new SqlCommand(sql, connection))
                {
                    command.Parameters.AddWithValue("@AccountId", accountId);
                    command.ExecuteNonQuery();
                }
            }
        }

        public void ReactivateAccount(int accountId)
        {
            using (SqlConnection connection = new SqlConnection(connectionString))
            {
                connection.Open();
                string sql = "UPDATE ChartOfAccounts SET IsActive = 1 WHERE AccountId = @AccountId";
                using (SqlCommand command = new SqlCommand(sql, connection))
                {
                    command.Parameters.AddWithValue("@AccountId", accountId);
                    command.ExecuteNonQuery();
                }
            }
        }

        public Account GetAccountByNumber(string accountNumber)
        {
            Account account = null;
            using (SqlConnection connection = new SqlConnection(connectionString))
            {
                connection.Open();
                string sql = "SELECT * FROM ChartOfAccounts WHERE AccountNumber = @AccountNumber AND IsActive = 1";
                using (SqlCommand command = new SqlCommand(sql, connection))
                {
                    command.Parameters.AddWithValue("@AccountNumber", accountNumber);
                    using (SqlDataReader reader = command.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            account = new Account
                            {
                                AccountId = (int)reader["AccountId"],
                                AccountNumber = (string)reader["AccountNumber"],
                                AccountName = (string)reader["AccountName"],
                                AccountType = (string)reader["AccountType"],
                                Description = reader["Description"] != DBNull.Value ? (string)reader["Description"] : null,
                                Balance = (decimal)reader["Balance"],
                                ParentAccountId = reader["ParentAccountId"] != DBNull.Value ? (int?)reader["ParentAccountId"] : null,
                                IsActive = (bool)reader["IsActive"]
                            };
                        }
                    }
                }
            }
            return account;
        }

        public void SaveJournalEntry(JournalEntry entry)
        {
            using (SqlConnection connection = new SqlConnection(connectionString))
            {
                connection.Open();
                using (SqlTransaction transaction = connection.BeginTransaction())
                {
                    try
                    {
                        string masterSql = @"INSERT INTO JournalEntries (EntryDate, Description) VALUES (@EntryDate, @Description); SELECT SCOPE_IDENTITY();";
                        int journalEntryId;
                        using (SqlCommand masterCommand = new SqlCommand(masterSql, connection, transaction))
                        {
                            masterCommand.Parameters.AddWithValue("@EntryDate", entry.EntryDate);
                            masterCommand.Parameters.AddWithValue("@Description", entry.Description);
                            journalEntryId = Convert.ToInt32(masterCommand.ExecuteScalar());
                        }

                        foreach (var line in entry.Lines)
                        {
                            string lineSql = @"INSERT INTO JournalEntryLines (JournalEntryId, AccountId, EntryType, Amount) VALUES (@JournalEntryId, @AccountId, @EntryType, @Amount)";
                            using (SqlCommand lineCommand = new SqlCommand(lineSql, connection, transaction))
                            {
                                lineCommand.Parameters.AddWithValue("@JournalEntryId", journalEntryId);
                                lineCommand.Parameters.AddWithValue("@AccountId", line.AccountId);
                                lineCommand.Parameters.AddWithValue("@EntryType", line.EntryType);
                                lineCommand.Parameters.AddWithValue("@Amount", line.Amount);
                                lineCommand.ExecuteNonQuery();
                            }
                        }
                        transaction.Commit();
                    }
                    catch (Exception)
                    {
                        transaction.Rollback();
                        throw;
                    }
                }
            }
        }

        // CORRECTED AND ADDED METHODS START HERE
        public decimal GetBeginningBalance(int accountId, DateTime startDate)
        {
            decimal beginningBalance = 0;
            using (var connection = new SqlConnection(connectionString))
            {
                connection.Open();
                // This simplified calculation works for Asset and Expense accounts.
                // A full system would need logic to handle Liability/Equity/Revenue balances differently.
                string sql = @"SELECT 
                                COALESCE(SUM(CASE WHEN jel.EntryType = 'Debit' THEN jel.Amount ELSE -jel.Amount END), 0)
                               FROM JournalEntryLines jel
                               JOIN JournalEntries je ON jel.JournalEntryId = je.JournalEntryId
                               WHERE jel.AccountId = @AccountId AND je.EntryDate < @StartDate";

                using (var command = new SqlCommand(sql, connection))
                {
                    command.Parameters.AddWithValue("@AccountId", accountId);
                    command.Parameters.AddWithValue("@StartDate", startDate.Date);
                    var result = command.ExecuteScalar();
                    if (result != DBNull.Value)
                    {
                        beginningBalance = Convert.ToDecimal(result);
                    }
                }
            }
            return beginningBalance;
        }

        public List<JournalEntry> GetJournalEntriesForAccount(int accountId, DateTime startDate, DateTime endDate)
        {
            var entries = new List<JournalEntry>();
            var entryDictionary = new Dictionary<int, JournalEntry>();

            using (var connection = new SqlConnection(connectionString))
            {
                connection.Open();
                // SQL to get all full journal entries that contain a line for the specified account in the date range
                string sql = @"SELECT je.JournalEntryId, je.EntryDate, je.Description, 
                                      jel.JournalEntryLineId, jel.AccountId, jel.EntryType, jel.Amount
                               FROM JournalEntries je
                               JOIN JournalEntryLines jel ON je.JournalEntryId = jel.JournalEntryId
                               WHERE je.JournalEntryId IN 
                                   (SELECT DISTINCT JournalEntryId FROM JournalEntryLines WHERE AccountId = @AccountId AND je.EntryDate >= @StartDate AND je.EntryDate <= @EndDate)
                               ORDER BY je.EntryDate, je.JournalEntryId";

                using (var command = new SqlCommand(sql, connection))
                {
                    command.Parameters.AddWithValue("@AccountId", accountId);
                    command.Parameters.AddWithValue("@StartDate", startDate.Date);
                    command.Parameters.AddWithValue("@EndDate", endDate.Date);

                    using (var reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            int currentEntryId = (int)reader["JournalEntryId"];
                            if (!entryDictionary.ContainsKey(currentEntryId))
                            {
                                var newEntry = new JournalEntry
                                {
                                    JournalEntryId = currentEntryId,
                                    EntryDate = (DateTime)reader["EntryDate"],
                                    Description = (string)reader["Description"]
                                };
                                entryDictionary.Add(currentEntryId, newEntry);
                                entries.Add(newEntry);
                            }

                            var line = new JournalEntryLine
                            {
                                JournalEntryLineId = (int)reader["JournalEntryLineId"],
                                JournalEntryId = currentEntryId,
                                AccountId = (int)reader["AccountId"],
                                EntryType = (string)reader["EntryType"],
                                Amount = (decimal)reader["Amount"]
                            };
                            entryDictionary[currentEntryId].Lines.Add(line);
                        }
                    }
                }
            }
            return entries;
        }




        // Add this new method inside the DatabaseService class

        /// <summary>
        /// Gets all Revenue and Expense accounts and calculates their net activity for a given period.
        /// For Revenue accounts, activity is (Credits - Debits).
        /// For Expense accounts, activity is (Debits - Credits).
        /// </summary>
        public List<Account> GetIncomeStatementAccounts(DateTime startDate, DateTime endDate)
        {
            var accounts = new List<Account>();
            using (var connection = new SqlConnection(connectionString))
            {
                connection.Open();
                string sql = @"
            SELECT 
                coa.AccountId, coa.AccountNumber, coa.AccountName, coa.AccountType,
                COALESCE(SUM(
                    CASE 
                        WHEN coa.AccountType = 'Revenue' THEN (CASE WHEN jel.EntryType = 'Credit' THEN jel.Amount ELSE -jel.Amount END)
                        WHEN coa.AccountType = 'Expense' THEN (CASE WHEN jel.EntryType = 'Debit' THEN jel.Amount ELSE -jel.Amount END)
                        ELSE 0 
                    END
                ), 0) AS PeriodBalance
            FROM ChartOfAccounts coa
            LEFT JOIN JournalEntryLines jel ON coa.AccountId = jel.AccountId
            LEFT JOIN JournalEntries je ON jel.JournalEntryId = je.JournalEntryId 
                AND je.EntryDate >= @StartDate AND je.EntryDate <= @EndDate
            WHERE coa.AccountType IN ('Revenue', 'Expense') AND coa.IsActive = 1
            GROUP BY coa.AccountId, coa.AccountNumber, coa.AccountName, coa.AccountType
            ORDER BY coa.AccountType, coa.AccountNumber;";

                using (var command = new SqlCommand(sql, connection))
                {
                    command.Parameters.AddWithValue("@StartDate", startDate.Date);
                    command.Parameters.AddWithValue("@EndDate", endDate.Date);

                    using (var reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            accounts.Add(new Account
                            {
                                AccountId = (int)reader["AccountId"],
                                AccountNumber = (string)reader["AccountNumber"],
                                AccountName = (string)reader["AccountName"],
                                AccountType = (string)reader["AccountType"],
                                Balance = (decimal)reader["PeriodBalance"] // Using the calculated balance for the period
                            });
                        }
                    }
                }
            }
            return accounts;
        }


        // In Services/DatabaseService.cs
        // REPLACE the existing GetBalanceSheetAccounts method with this new one.

        /// <summary>
        /// Gets all Asset, Liability, and Equity accounts with their calculated balances as of a specific date,
        /// including the calculated Retained Earnings for the period.
        /// </summary>
        public List<Account> GetBalanceSheetAccounts(DateTime asOfDate)
        {
            var accounts = new List<Account>();
            using (var connection = new SqlConnection(connectionString))
            {
                connection.Open();

                // Step 1: Get the base balances for all A, L, E accounts
                string sql = @"
            SELECT 
                coa.AccountId, coa.AccountNumber, coa.AccountName, coa.AccountType,
                COALESCE(SUM(
                    CASE 
                        WHEN coa.AccountType IN ('Asset') THEN (CASE WHEN jel.EntryType = 'Debit' THEN jel.Amount ELSE -jel.Amount END)
                        WHEN coa.AccountType IN ('Liability', 'Equity') THEN (CASE WHEN jel.EntryType = 'Credit' THEN jel.Amount ELSE -jel.Amount END)
                        ELSE 0 
                    END
                ), 0) AS CalculatedBalance
            FROM ChartOfAccounts coa
            LEFT JOIN JournalEntryLines jel ON coa.AccountId = jel.AccountId
            LEFT JOIN JournalEntries je ON jel.JournalEntryId = je.JournalEntryId 
                AND je.EntryDate <= @AsOfDate
            WHERE coa.AccountType IN ('Asset', 'Liability', 'Equity') AND coa.IsActive = 1
            GROUP BY coa.AccountId, coa.AccountNumber, coa.AccountName, coa.AccountType
            ORDER BY coa.AccountType, coa.AccountNumber;";

                using (var command = new SqlCommand(sql, connection))
                {
                    command.Parameters.AddWithValue("@AsOfDate", asOfDate.Date);
                    using (var reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            accounts.Add(new Account
                            {
                                AccountId = (int)reader["AccountId"],
                                AccountNumber = (string)reader["AccountNumber"],
                                AccountName = (string)reader["AccountName"],
                                AccountType = (string)reader["AccountType"],
                                Balance = (decimal)reader["CalculatedBalance"]
                            });
                        }
                    }
                }

                // Step 2: Calculate lifetime Net Income (all revenues - all expenses up to the date)
                string netIncomeSql = @"
            SELECT COALESCE(SUM(
                CASE 
                    WHEN coa.AccountType = 'Revenue' THEN (CASE WHEN jel.EntryType = 'Credit' THEN jel.Amount ELSE -jel.Amount END)
                    WHEN coa.AccountType = 'Expense' THEN (CASE WHEN jel.EntryType = 'Debit' THEN -jel.Amount ELSE jel.Amount END)
                    ELSE 0 
                END
            ), 0)
            FROM ChartOfAccounts coa
            JOIN JournalEntryLines jel ON coa.AccountId = jel.AccountId
            JOIN JournalEntries je ON jel.JournalEntryId = je.JournalEntryId 
                AND je.EntryDate <= @AsOfDate
            WHERE coa.AccountType IN ('Revenue', 'Expense');";

                decimal netIncome;
                using (var command = new SqlCommand(netIncomeSql, connection))
                {
                    command.Parameters.AddWithValue("@AsOfDate", asOfDate.Date);
                    netIncome = Convert.ToDecimal(command.ExecuteScalar());
                }

                // Step 3: Add the calculated Net Income to the Retained Earnings account's balance
                var retainedEarningsAccount = accounts.FirstOrDefault(acc => acc.AccountNumber == "3100");
                if (retainedEarningsAccount != null)
                {
                    retainedEarningsAccount.Balance += netIncome;
                }
            }
            return accounts;
        }











    }
}