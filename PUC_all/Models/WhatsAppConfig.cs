namespace PUC_all.Models
{
    public class WhatsAppConfig
    {
        public string ApiUrl { get; set; }
        public string WabaNumber { get; set; }
        public string ApiKey { get; set; }
        public string WorkflowId { get; set; }
        public string CampaignId { get; set; }
        public string TemplateName { get; set; }      // ADD THIS
        public string LanguageCode { get; set; }      // ADD THIS
        public string MessageFooter { get; set; }
    }
}
