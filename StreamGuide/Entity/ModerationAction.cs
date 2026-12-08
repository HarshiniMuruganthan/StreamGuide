
using System;

namespace StreamGuide.Entity
{
    public class ModerationAction
    {
        // Private fields
        private int actionID;
        private int messageID;
        private string actionType = string.Empty;
        private string reason = string.Empty;
        private DateTime actedAt;

        // Default constructor
        public ModerationAction()
        {
        }

        // Parameterized constructor
        public ModerationAction(int actionID, int messageID, string actionType,
                                string reason, DateTime actedAt)
        {
            ActionID = actionID;
            MessageID = messageID;
            ActionType = actionType;
            Reason = reason;
            ActedAt = actedAt;
        }

        // ActionID property
        public int ActionID
        {
            get { return actionID; }
            set
            {
                if (value <= 0)
                    throw new ArgumentException("Action ID must be greater than zero");

                actionID = value;
            }
        }

        // MessageID property
        public int MessageID
        {
            get { return messageID; }
            set
            {
                if (value <= 0)
                    throw new ArgumentException("Message ID must be greater than zero");

                messageID = value;
            }
        }

        // ActionType property
        public string ActionType
        {
            get { return actionType; }
            set
            {
                if (string.IsNullOrWhiteSpace(value))
                    throw new ArgumentException("Action type cannot be empty");

                actionType = value;
            }
        }

        // Reason property
        public string Reason
        {
            get { return reason; }
            set
            {
                if (string.IsNullOrWhiteSpace(value))
                    throw new ArgumentException("Reason cannot be empty");

                reason = value;
            }
        }

        // ActedAt property
        public DateTime ActedAt
        {
            get { return actedAt; }
            set
            {
                if (value == default)
                    throw new ArgumentException("Action date is required");

                actedAt = value;
            }
        }
    }
}
