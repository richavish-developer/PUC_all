using Microsoft.Extensions.Configuration;
using PUC_all.Models;

namespace PUC_all.Services
{
    public interface ISmsConfigService
    {
        SmsConfig GetSmsConfigByUsername(string username);
    }

    public class SmsConfigService : ISmsConfigService
    {
        private readonly IConfiguration _configuration;

        public SmsConfigService(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public SmsConfig GetSmsConfigByUsername(string username)
        {
            string configSection = username.ToLower() switch
            {
                "sagarpuc" => "SagarPUC",
                _ => ""
            };

            var config = new SmsConfig
            {
                ApiUrl = _configuration[$"SmsSettings:{configSection}:ApiUrl"],
                Username = _configuration[$"SmsSettings:{configSection}:Username"],
                Password = _configuration[$"SmsSettings:{configSection}:Password"],
                SenderId = _configuration[$"SmsSettings:{configSection}:SenderId"],
                MessageBody = _configuration[$"SmsSettings:{configSection}:MessageBody"],
                TempId = _configuration[$"SmsSettings:{configSection}:TempId"]
            };

            System.Diagnostics.Debug.WriteLine($"📱 SMS Config loaded for '{username}' using section '{configSection}'");

            return config;
        }
    }
}
