using Microsoft.Extensions.Configuration;
using PUC_all.Models;

namespace PUC_all.Services
{
    public interface IWhatsAppConfigService
    {
        WhatsAppConfig GetWhatsAppConfigByUsername(string username);
    }

    public class WhatsAppConfigService : IWhatsAppConfigService
    {
        private readonly IConfiguration _configuration;

        public WhatsAppConfigService(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public WhatsAppConfig GetWhatsAppConfigByUsername(string username)
        {
            string configSection = username.ToLower() switch
            {
                "sagarpuc" => "SagarPUC",
                _ => ""
            };

            var config = new WhatsAppConfig
            {
                ApiUrl = _configuration[$"WhatsAppSettings:{configSection}:ApiUrl"],
                WabaNumber = _configuration[$"WhatsAppSettings:{configSection}:WabaNumber"],
                ApiKey = _configuration[$"WhatsAppSettings:{configSection}:ApiKey"],
                WorkflowId = _configuration[$"WhatsAppSettings:{configSection}:WorkflowId"],
                CampaignId = _configuration[$"WhatsAppSettings:{configSection}:CampaignId"],
                TemplateName = _configuration[$"WhatsAppSettings:{configSection}:TemplateName"],      // ADD
                LanguageCode = _configuration[$"WhatsAppSettings:{configSection}:LanguageCode"],      // ADD
                MessageFooter = _configuration[$"WhatsAppSettings:{configSection}:MessageFooter"]
            };

            System.Diagnostics.Debug.WriteLine($"📱 WhatsApp Config loaded for '{username}' using section '{configSection}'");

            return config;
        }

    }
}
