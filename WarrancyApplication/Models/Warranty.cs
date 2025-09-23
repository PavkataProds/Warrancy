using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace WarrancyApplication.Models
{
    public class Warranty : Document
    {
        public DateTime ExpirationDate { get; set; }
        public required string ProductName { get; set; }
        public required string SerialNumber { get; set; }
        [JsonIgnore]
        public string Category { get; set; } = "Uncategorized";
    }
}
