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
        public required DateTime WarrantyStart { get; set; }
        public required DateTime ExpirationDate { get; set; }
        public required string ProductName { get; set; }
        public string? SerialNumber { get; set; }
        public required string Category { get; set; }

        [JsonIgnore]
        public double Progress
        {
            get
            {
                var totalDuration = (ExpirationDate - WarrantyStart).TotalDays;
                var elapsedDuration = (DateTime.Now - WarrantyStart).TotalDays;
                
                if (elapsedDuration >= totalDuration)
                    return 1.0;
                if (elapsedDuration <= 0)
                    return 0.0;
                
                return elapsedDuration / totalDuration;
            }
        }
    }
}
