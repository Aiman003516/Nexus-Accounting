namespace AccountingSoftware.Models
{
    /// <summary>
    /// Represents a single account in the Chart of Accounts.
    /// This class models the ChartOfAccounts table in the database.
    /// </summary>
    public class Account
    {
        /// <summary>
        /// The primary key for the account.
        /// </summary>
        public int AccountId { get; set; }

        /// <summary>
        /// The user-defined account number (e.g., "1010").
        /// </summary>
        public string AccountNumber { get; set; }

        /// <summary>
        /// The descriptive name of the account (e.g., "Cash").
        /// </summary>
        public string AccountName { get; set; }

        /// <summary>
        /// The type of account (Asset, Liability, Equity, Revenue, Expense).
        /// </summary>
        public string AccountType { get; set; }

        /// <summary>
        /// An optional, longer description of the account's purpose.
        /// </summary>
        public string Description { get; set; }

        /// <summary>
        /// The current balance of the account.
        /// </summary>
        public decimal Balance { get; set; }

        /// <summary>
        /// The ID of the parent account for creating a hierarchy. Null for top-level accounts.
        /// </summary>
        public int? ParentAccountId { get; set; } // The '?' makes the int nullable

        /// <summary>
        /// A flag to indicate if the account is active or has been deactivated.
        /// </summary>
        public bool IsActive { get; set; }
    }
}