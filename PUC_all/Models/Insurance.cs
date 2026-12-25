using System.ComponentModel.DataAnnotations;

namespace PUC_all.Models
{
    public class Insurance
    {
        [Key]
        public int InsuranceId { get; set; }

        public int ClientId { get; set; } // ✅ Identifies which client owns this insurance
        public string? VehicleNo { get; set; }
        public string? OwnerName { get; set; }
        public string? MobileNo { get; set; }
        public string? InsuranceCompany { get; set; }
        public string? PolicyNumber { get; set; }
        public DateTime StartDate { get; set; }
        public int? PolicyTerm { get; set; }
        public DateTime ReminderDate { get; set; }
        public DateTime EndDate { get; set; }
        public decimal? PremiumAmount { get; set; }
        public string? VehicleType { get; set; }
        public string? UserName { get; set; }
        public string? Branch { get; set; }
        public DateTime CreatedDate { get; set; }

    }
}
