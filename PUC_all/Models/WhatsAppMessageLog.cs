namespace PUC_all.Models
{
    public class WhatsAppMessageLog
    {
        public int Id { get; set; }
        public string UserName { get; set; }
        public string Branch { get; set; }
        public string VehicleNo { get; set; }
        public string MobileNo { get; set; }
        public string MessageType { get; set; }  
        public string MessageBody { get; set; }
        public DateTime SentDate { get; set; }
        public bool IsSuccess { get; set; }
        public string Response { get; set; }
        public string MessageId { get; set; }
    }
}
