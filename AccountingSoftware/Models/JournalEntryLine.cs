namespace AccountingSoftware.Models
{
    /// <summary>
    /// Represents a single detail line within a JournalEntry (either a debit or a credit).
    /// </summary>
    public class JournalEntryLine
    {
        /// <summary>
        /// The primary key for the journal entry line.
        /// </summary>
        public int JournalEntryLineId { get; set; }

        /// <summary>
        /// The foreign key linking this line to its master JournalEntry.
        /// </summary>
        public int JournalEntryId { get; set; }

        /// <summary>
        /// The foreign key linking this line to a specific account in the Chart of Accounts.
        /// </summary>
        public int AccountId { get; set; }

        /// <summary>
        /// The type of entry, must be either "Debit" or "Credit".
        /// </summary>
        public string EntryType { get; set; }

        /// <summary>
        /// The amount of the debit or credit.
        /// </summary>
        public decimal Amount { get; set; }
    }
}