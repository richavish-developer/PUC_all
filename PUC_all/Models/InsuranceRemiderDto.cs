namespace PUC_all.Models
{
    public class InsuranceReminderDto
    {
        public int InsuranceId { get; set; }
        public string? VehicleNo { get; set; }
        public string? OwnerName { get; set; }
        public string? MobileNo { get; set; }
        public string? InsuranceCompany { get; set; }
        public string? PolicyNumber { get; set; }
        public string? StartDate { get; set; }        
        public int? PolicyTerm { get; set; }
        public string? ReminderDate { get; set; }    
        public string? EndDate { get; set; }        
        public decimal? PremiumAmount { get; set; }
        public string? VehicleType { get; set; }
    }
}
