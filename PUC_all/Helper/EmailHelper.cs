
    using System.Net;
    using System.Net.Mail;

    namespace PUC.Helpers
    {
        public class EmailResult
        {
            public bool Success { get; set; }
            public string Message { get; set; }
        }

        public class EmailHelper
        {
            public static EmailResult SendOTPEmail(string toEmail, string userName, string otp)
            {
                try
                {
                    MailMessage msg = new MailMessage();
                    msg.To.Add(toEmail);
                    msg.Subject = "Password Reset OTP - PUC Management System";
                    msg.Body = GetOTPEmailTemplate(userName, otp);
                    msg.IsBodyHtml = true;

                    return SendViaGoDaddy(msg);
                }
                catch (Exception ex)
                {
                    return new EmailResult { Success = false, Message = ex.Message };
                }
            }

            private static EmailResult SendViaGoDaddy(MailMessage msg)
            {
                try
                {
                    using (SmtpClient client = new SmtpClient())
                    {
                        msg.From = new MailAddress("nilesh@technoviewer.com");

                        client.Host = "relay-hosting.secureserver.net";
                        client.Port = 25;
                        client.UseDefaultCredentials = false;
                        client.Credentials = new NetworkCredential("nilesh@technoviewer.com", "Gujarat@2025");
   

                        client.Send(msg);
                        return new EmailResult { Success = true, Message = "Email sent successfully" };
                    }
                }
                catch (Exception ex)
                {
                    try
                    {
                        using (SmtpClient client = new SmtpClient())
                        {
                            msg.From = new MailAddress("nilesh@technoviewer.com");

                            client.Host = "smtpout.secureserver.net";
                            client.Port = 587;
                            client.UseDefaultCredentials = false;
                            client.Credentials = new NetworkCredential("nilesh@technoviewer.com", "Gujarat@2025");
   

                            client.Send(msg);
                            return new EmailResult { Success = true, Message = "Email sent!" };
                        }
                    }
                    catch (Exception ex2)
                    {
                        return new EmailResult { Success = false, Message = $"Email failed: {ex.Message} | {ex2.Message}" };
                    }
                }
            }

            private static string GetOTPEmailTemplate(string userName, string otp)
            {
                return $@"
<!DOCTYPE html>
<html>
<head>
    <style>
        body {{ font-family: Arial, sans-serif; background-color: #f4f4f4; margin: 0; padding: 0; }}
        .container {{ max-width: 600px; margin: 50px auto; background: white; border-radius: 15px; overflow: hidden; box-shadow: 0 10px 30px rgba(0,0,0,0.1); }}
        .header {{ background: linear-gradient(135deg, #0066FF 0%, #00CFC1 100%); color: white; padding: 30px; text-align: center; }}
        .header h1 {{ margin: 0; font-size: 28px; }}
        .content {{ padding: 40px 30px; text-align: center; }}
        .otp-box {{ background: #f8f9fa; border: 3px dashed #0066FF; padding: 20px; border-radius: 10px; margin: 30px 0; }}
        .otp-code {{ font-size: 36px; font-weight: bold; color: #0066FF; letter-spacing: 8px; }}
        .footer {{ background: #f8f9fa; padding: 20px; text-align: center; color: #6c757d; font-size: 14px; }}
        .warning {{ color: #dc3545; font-weight: bold; margin-top: 20px; }}
    </style>
</head>
<body>
    <div class='container'>
        <div class='header'>
            <h1>🔒 Password Reset Request</h1>
        </div>
        <div class='content'>
            <p>Hello <strong>{userName}</strong>,</p>
            <p>You requested to reset your password. Use the OTP below to proceed:</p>
            
            <div class='otp-box'>
                <p style='margin: 0; font-size: 14px; color: #6c757d;'>Your One-Time Password</p>
                <div class='otp-code'>{otp}</div>
            </div>
            
            <p>This OTP is valid for <strong>10 minutes</strong>.</p>
            <p class='warning'>⚠️ If you did not request this, please ignore this email or contact support.</p>
        </div>
        <div class='footer'>
            <p>&copy; 2025 PUC Management System. All rights reserved.</p>
            <p>This is an automated email. Please do not reply.</p>
        </div>
    </div>
</body>
</html>";
            }
        }
    }

