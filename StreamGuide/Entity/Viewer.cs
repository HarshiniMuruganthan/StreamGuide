
using System;

namespace StreamGuide.Entity
{
    public class Viewer
    {
        // Private fields
        private int viewerID;
        private string username = string.Empty;
        private string email = string.Empty;

        // Default constructor
        public Viewer()
        {
        }

        // Parameterized constructor
        public Viewer(int viewerID, string username, string email)
        {
            ViewerID = viewerID;
            Username = username;
            Email = email;
        }

        // ViewerID property
        public int ViewerID
        {
            get
            {
                return viewerID;
            }
            set
            {
                if (value <= 0)
                    throw new ArgumentException("Viewer ID must be greater than zero");

                viewerID = value;
            }
        }

        // Username property
        public string Username
        {
            get
            {
                return username;
            }
            set
            {
                if (string.IsNullOrWhiteSpace(value))
                    throw new ArgumentException("Username cannot be empty");

                username = value;
            }
        }

        // Email property
        public string Email
        {
            get
            {
                return email;
            }
            set
            {
                if (string.IsNullOrWhiteSpace(value) || !value.Contains("@"))
                    throw new ArgumentException("Invalid email address");

                email = value;
            }
        }
    }
}
