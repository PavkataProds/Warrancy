using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace WarrancyApplication.Models
{
    public class Warranty
    {
        required public string Title { get; set; }
        required public string Category { get; set; }
        public DateTime PurchaseDate { get; set; }
        public DateTime ExpiryDate { get; set; }
        required public string ImageUrl { get; set; }

        public int DaysTotal => (ExpiryDate - PurchaseDate).Days;
        public int DaysLeft => Math.Max((ExpiryDate - DateTime.Now).Days, 0);
        public double Progress => DaysTotal > 0 ? (double)DaysLeft / DaysTotal : 0;
    }
}
