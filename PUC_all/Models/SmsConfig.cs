namespace PUC_all.Models
{
    public class SmsConfig
    {
        public string ApiUrl { get; set; }
        public string Username { get; set; }
        public string Password { get; set; }
        public string SenderId { get; set; }
        public string MessageBody { get; set; }
        public string ApiType { get; set; }
        public bool UseUnicode { get; set; }
        public string? EntityId { get; set; }       
        public string? TempId { get; set; }       
        public string? AccUsage { get; set; }      
    }

}
