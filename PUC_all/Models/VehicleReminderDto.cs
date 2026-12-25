namespace PUC_all.Models
    {
        public class VehicleReminderDto
        {
            public int CustomerId { get; set; }
            public string MobileNo { get; set; }
            public string VehicleNo { get; set; }
            public string Name { get; set; }
            public string StartDate { get; set; }
            public string? Month { get; set; }
            public string ReminderDate { get; set; }
            public string EndDate { get; set; }
          
        }
    }

