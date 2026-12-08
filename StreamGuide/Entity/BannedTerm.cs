
using System;

namespace StreamGuide.Entity
{
    public class BannedTerm
    {
        // Private fields
        private int termID;
        private string term = string.Empty;
        private string severity = string.Empty;

        // Default constructor
        public BannedTerm()
        {
        }

        // Parameterized constructor
        public BannedTerm(int termID, string term, string severity)
        {
            TermID = termID;
            Term = term;
            Severity = severity;
        }

        // TermID property
        public int TermID
        {
            get { return termID; }
            set
            {
                if (value <= 0)
                    throw new ArgumentException("Term ID must be greater than zero");

                termID = value;
            }
        }

        // Term property
        public string Term
        {
            get { return term; }
            set
            {
                if (string.IsNullOrWhiteSpace(value))
                    throw new ArgumentException("Banned term cannot be empty");

                term = value;
            }
        }

        // Severity property
        public string Severity
        {
            get { return severity; }
            set
            {
                if (string.IsNullOrWhiteSpace(value))
                    throw new ArgumentException("Severity cannot be empty");

                severity = value;
            }
        }
    }
}
