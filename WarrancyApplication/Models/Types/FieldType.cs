namespace WarrancyApplication.Models.Types
{
    /// <summary>
    /// Represents the different types of fields that can be used in a document template.
    /// Must match the backend enum.
    /// </summary>
    public enum FieldType
    {
        /// <summary>Single-line text input</summary>
        Text = 0,
        
        /// <summary>Multi-line text input</summary>
        TextArea = 1,
        
        /// <summary>Numeric input</summary>
        Number = 2,
        
        /// <summary>Date picker</summary>
        Date = 3,
        
        /// <summary>Single selection dropdown</summary>
        Dropdown = 4,
        
        /// <summary>Multiple selection options</summary>
        MultiSelect = 5,
        
        /// <summary>True/False toggle</summary>
        Boolean = 6,
        
        /// <summary>Email address input with validation</summary>
        Email = 7,
        
        /// <summary>Phone number input with validation</summary>
        Phone = 8,
        
        /// <summary>URL input with validation</summary>
        Url = 9,
        
        /// <summary>Currency/money input with formatting</summary>
        Currency = 10,
        
        /// <summary>Image upload (stored as blob URL)</summary>
        Image = 11,
        
        /// <summary>File/document upload (stored as blob URL)</summary>
        File = 12
    }
}
