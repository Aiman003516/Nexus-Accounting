using System;
using System.Collections.Generic;

namespace AccountingSoftware.Models
{
    /// <summary>
    /// Represents the master record for a single financial transaction (a journal entry).
    /// It contains one or more detail lines (JournalEntryLine).
    /// </summary>
    public class JournalEntry
    {
        /// <summary>
        /// The primary key for the journal entry.
        /// </summary>
        public int JournalEntryId { get; set; }

        /// <summary>
        /// The date the transaction occurred.
        /// </summary>
        public DateTime EntryDate { get; set; }

        /// <summary>
        /// A description of the transaction (e.g., "Monthly Office Rent").
        /// </summary>
        public string Description { get; set; }

        /// <summary>
        /// The date and time the entry was officially posted to the ledger.
        /// Null if the entry is a draft.
        /// </summary>
        public DateTime? PostedDate { get; set; }

        /// <summary>
        /// A collection of all the debit and credit lines for this entry.
        /// The sum of debit amounts must equal the sum of credit amounts.
        /// </summary>
        public List<JournalEntryLine> Lines { get; set; }

        public JournalEntry()
        {
            // Initialize the list to prevent null reference errors
            Lines = new List<JournalEntryLine>();
        }
    }
}