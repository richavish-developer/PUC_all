using Azure.Core;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using PUC.Controllers;
using PUC.Filters;
using PUC_all.Helper;
using PUC.Helpers;
using PUC_all.Models;
using PUC.Services;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Text;
using PUC_all.Services;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;

public class HomeController : Controller
{
    private readonly ILogger<HomeController> _logger;
    private readonly ApplicationDbContext _context;
    private readonly ISmsConfigService _smsConfigService;
    private readonly IWhatsAppConfigService _whatsappConfigService;
    private readonly IConfiguration _configuration;
    private readonly ISmsLogQueue _smsLogQueue;

    public HomeController(
        ILogger<HomeController> logger,
        ApplicationDbContext context,
        ISmsConfigService smsConfigService,
        IWhatsAppConfigService whatsappConfigService,
        IConfiguration configuration,
        ISmsLogQueue smsLogQueue)
    {
        _logger = logger;
        _context = context;
        _smsConfigService = smsConfigService;
        _whatsappConfigService = whatsappConfigService;
        _configuration = configuration;
        _smsLogQueue = smsLogQueue;
    }

    public IActionResult Index()
    {
        return View();
    }

    [HttpGet]
    public IActionResult Login()
    {
        return View();
    }

    [HttpPost]
    public IActionResult Login(string UserName, string Password)
    {
        try
          {
            System.Diagnostics.Debug.WriteLine($"🔐 Login attempt: {UserName}");

            if (string.IsNullOrEmpty(UserName) || string.IsNullOrEmpty(Password))
            {
                ViewBag.ErrorMessage = "Username and Password are required.";
                return View();
            }

            var user = _context.Login.FirstOrDefault(u =>
                u.UserName == UserName && u.Password == Password);

            if (user == null)
            {
                System.Diagnostics.Debug.WriteLine($"❌ Login failed: User not found or wrong password");
                ViewBag.ErrorMessage = "Invalid username or password.";
                return View();
            }

            //if (string.IsNullOrEmpty(user.VehicleTableName))
            //{
            //    ViewBag.ErrorMessage = "Your account is not properly configured. Please contact administrator.";
            //    return View();
           //}


            var userData = new UserCookieData
            {
                UserId = user.Id,
                UserName = user.UserName,
                Name = user.Name,
                Branch = user.Branch
            };

            UserCookieHelper.SetUserDataCookie(Response, userData);

            System.Diagnostics.Debug.WriteLine($"✅ Cookie set for user: {UserName}");
            System.Diagnostics.Debug.WriteLine($"📝 Cookie value: UserId={userData.UserId}, UserName={userData.UserName}");

            return RedirectToAction("Create", "Vehicle");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"❌ Login exception: {ex.Message}");
            System.Diagnostics.Debug.WriteLine($"Stack: {ex.StackTrace}");
            ViewBag.ErrorMessage = $"Error: {ex.Message}";
            return View();
        }
    }

    private DateTime GetISTDateTime()
    {
        try
        {
            TimeZoneInfo istZone = TimeZoneInfo.FindSystemTimeZoneById("India Standard Time");
            return TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, istZone);
        }
        catch
        {
            try
            {
                TimeZoneInfo istZone = TimeZoneInfo.FindSystemTimeZoneById("Asia/Kolkata");
                return TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, istZone);
            }
            catch
            {
                return DateTime.UtcNow.AddHours(5).AddMinutes(30);
            }
        }
    }


    [HttpGet]
    public IActionResult Logout()
    {
        try
        {
            var userData = UserCookieHelper.GetUserDataFromCookie(Request);

            if (userData != null)
            {
                var user = _context.Login.FirstOrDefault(u => u.Id == userData.UserId);
                if (user != null)
                {
                  
                    _context.SaveChanges();
                    System.Diagnostics.Debug.WriteLine($"User {userData.UserName} logged out");
                }
            }

            UserCookieHelper.RemoveUserDataCookie(Response);
            Response.Cookies.Delete("PUC_UserId");
            HttpContext.Session.Clear();

            return RedirectToAction("Index");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Logout error: {ex.Message}");
            return RedirectToAction("Index");
        }
    }

    [HttpGet]
    public IActionResult Register()
    {
        return View();
    }

    [HttpPost]
    public IActionResult Register(Login model)
    {
        if (ModelState.IsValid)
        {
            try
            {
                var existingUser = _context.Login.FirstOrDefault(u => u.UserName == model.UserName);
                if (existingUser != null)
                {
                    ViewBag.ErrorMessage = "Username already exists. Please choose a different username.";
                    return View(model);
                }

                _context.Login.Add(model);
                _context.SaveChanges();

                ViewBag.SuccessMessage = "Registration successful! Your account will be activated by administrator.";
                ViewBag.RedirectToLogin = true;
                return View();
            }
            catch (Exception ex)
            {
                ViewBag.ErrorMessage = "An error occurred during registration. Please try again.";
                return View(model);
            }
        }

        ViewBag.ErrorMessage = "Please fill in all required fields correctly.";
        return View(model);
    }

    [HttpGet]
    public IActionResult ForgotPassword()
    {
        return View();
    }

    [HttpPost]
    public IActionResult ForgotPassword(string UserName)
    {
        if (string.IsNullOrEmpty(UserName))
        {
            ViewBag.ErrorMessage = "Please enter your username.";
            return View();
        }

        var user = _context.Login.FirstOrDefault(u => u.UserName == UserName);

        if (user == null)
        {
            ViewBag.ErrorMessage = "Username not found.";
            return View();
        }

        if (string.IsNullOrEmpty(user.EmailId))
        {
            ViewBag.ErrorMessage = "No email associated with this account. Please contact administrator.";
            return View();
        }

        Random random = new Random();
        string otp = random.Next(100000, 999999).ToString();

        HttpContext.Session.SetString("ResetOTP", otp);
        HttpContext.Session.SetString("ResetUsername", UserName);
        HttpContext.Session.SetString("OTPTimestamp", GetISTDateTime().ToString());

        var emailResult = EmailHelper.SendOTPEmail(user.EmailId, user.Name, otp);

        if (emailResult.Success)
        {
            TempData["SuccessMessage"] = $"OTP sent to your email: {MaskEmail(user.EmailId)}";
            return RedirectToAction("VerifyOTP");
        }
        else
        {
            ViewBag.ErrorMessage = $"Failed to send OTP: {emailResult.Message}";
            return View();
        }
    }

    [HttpGet]
    public IActionResult VerifyOTP()
    {
        var username = HttpContext.Session.GetString("ResetUsername");

        if (string.IsNullOrEmpty(username))
        {
            return RedirectToAction("ForgotPassword");
        }

        return View();
    }

    [HttpPost]
    public IActionResult VerifyOTP(string OTP)
    {
        var storedOTP = HttpContext.Session.GetString("ResetOTP");
        var username = HttpContext.Session.GetString("ResetUsername");
        var timestampStr = HttpContext.Session.GetString("OTPTimestamp");

        if (string.IsNullOrEmpty(storedOTP) || string.IsNullOrEmpty(username))
        {
            ViewBag.ErrorMessage = "Session expired. Please request a new OTP.";
            return View();
        }

        DateTime timestamp = DateTime.Parse(timestampStr);
        if ((GetISTDateTime() - timestamp).TotalMinutes > 10)
        {
            HttpContext.Session.Remove("ResetOTP");
            ViewBag.ErrorMessage = "OTP expired. Please request a new one.";
            return View();
        }

        if (OTP == storedOTP)
        {
            return RedirectToAction("ResetPassword");
        }
        else
        {
            ViewBag.ErrorMessage = "Invalid OTP. Please try again.";
            return View();
        }
    }

    [HttpGet]
    public IActionResult ResetPassword()
    {
        var username = HttpContext.Session.GetString("ResetUsername");

        if (string.IsNullOrEmpty(username))
        {
            return RedirectToAction("ForgotPassword");
        }

        return View();
    }

    [HttpPost]
    public IActionResult ResetPassword(string NewPassword, string ConfirmPassword)
    {
        var username = HttpContext.Session.GetString("ResetUsername");

        if (string.IsNullOrEmpty(username))
        {
            return RedirectToAction("ForgotPassword");
        }

        if (string.IsNullOrEmpty(NewPassword) || NewPassword != ConfirmPassword)
        {
            ViewBag.ErrorMessage = "Passwords do not match.";
            return View();
        }

        if (NewPassword.Length < 6)
        {
            ViewBag.ErrorMessage = "Password must be at least 6 characters long.";
            return View();
        }

        var user = _context.Login.FirstOrDefault(u => u.UserName == username);
        if (user != null)
        {
            user.Password = NewPassword;
            _context.SaveChanges();

            HttpContext.Session.Remove("ResetOTP");
            HttpContext.Session.Remove("ResetUsername");
            HttpContext.Session.Remove("OTPTimestamp");

            TempData["SuccessMessage"] = "Password reset successfully! Please login with your new password.";
            return RedirectToAction("Login");
        }

        ViewBag.ErrorMessage = "User not found.";
        return View();
    }

    private string MaskEmail(string email)
    {
        var parts = email.Split('@');
        if (parts.Length == 2)
        {
            var localPart = parts[0];
            if (localPart.Length > 2)
            {
                return localPart.Substring(0, 2) + "***@" + parts[1];
            }
        }
        return email;
    }

    [HttpGet]
    public IActionResult Dashboard(string type = "puc")
    {
        var userData = UserCookieHelper.GetUserDataFromCookie(Request);

        if (userData == null)
        {
            return RedirectToAction("Login", "Home");
        }

        DateTime dt = GetISTDateTime();

        ViewBag.UserId = userData.UserId;
        ViewBag.Username = userData.UserName;
        ViewBag.Name = userData.Name;
        ViewBag.Branch = userData.Branch;
        ViewBag.TodayDate = dt.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
        ViewBag.Type = type;

        // SMS Stats
        var smsSentToday = CheckIfSMSSentToday(userData.UserName, dt.Date);
        ViewBag.SMSSentToday = smsSentToday;

        var smsCountToday = GetSMSCountToday(userData.UserName, dt.Date);
        ViewBag.SMSCountToday = smsCountToday;

        var failedSmsCount = GetFailedSMSCountToday(userData.UserName, userData.Branch, dt.Date);
        ViewBag.FailedSMSCount = failedSmsCount;

        // WhatsApp Stats
        var whatsappCountToday = GetWhatsAppCountToday(userData.UserName, dt.Date);
        ViewBag.WhatsAppCountToday = whatsappCountToday;

        var failedWhatsAppCount = GetFailedWhatsAppCountToday(userData.UserName, dt.Date);
        ViewBag.FailedWhatsAppCount = failedWhatsAppCount;

        return View();
    }

    // Add these helper methods in your HomeController

    private int GetWhatsAppCountToday(string username, DateTime date)
    {
        try
        {
            return _context.WhatsAppMessageLog
                .Count(w => w.UserName == username
                         && w.SentDate.Date == date
                         && w.IsSuccess);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"❌ GetWhatsAppCountToday Error: {ex.Message}");
            return 0;
        }
    }

    private int GetFailedWhatsAppCountToday(string username, DateTime date)
    {
        try
        {
            return _context.WhatsAppMessageLog
                .Count(w => w.UserName == username
                         && w.SentDate.Date == date
                         && !w.IsSuccess);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"❌ GetFailedWhatsAppCountToday Error: {ex.Message}");
            return 0;
        }
    }

    [HttpPost]
    public JsonResult GetDashboardDataAjax(string type = "puc")
    {
        try
        {
            var userData = UserCookieHelper.GetUserDataFromCookie(Request);

            if (userData == null || string.IsNullOrEmpty(userData.UserName))
            {
                return Json(new { success = false, message = "Session expired. Please login again." });
            }

            DateTime dt = GetISTDateTime();

            if (type == "insurance")
            {
                var insurancePolicies = GetInsurancePoliciesByReminderDate(dt.Date);

                return Json(new
                {
                    success = true,
                    type = "insurance",
                    count = insurancePolicies.Count,
                    data = insurancePolicies
                }, new System.Text.Json.JsonSerializerOptions
                {
                    PropertyNamingPolicy = null // Keeps PascalCase
                });
            }
            else
            {
                var vehicles = GetVehiclesByReminderDate(dt.Date);

                return Json(new
                {
                    success = true,
                    type = "puc",
                    count = vehicles.Count,
                    data = vehicles
                }, new System.Text.Json.JsonSerializerOptions
                {
                    PropertyNamingPolicy = null // Keeps PascalCase
                });
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"❌ GetDashboardDataAjax Error: {ex.Message}");
            System.Diagnostics.Debug.WriteLine($"Stack: {ex.StackTrace}");
            return Json(new { success = false, message = "Error loading dashboard data: " + ex.Message });
        }
    }

    private int GetFailedSMSCountToday(string userName, string branch, DateTime date)
    {
        try
        {
            var failedCount = _context.SmsLog
                .Where(s => s.UserName == userName
                            && s.Branch == branch
                            && !s.IsSuccess
                            && s.SentDate >= date
                            && s.SentDate < date.AddDays(1))
                .Count();

            return failedCount;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[ERROR] GetFailedSMSCountToday: {ex.Message}");
            return 0;
        }
    }

    [ServiceFilter(typeof(AuthenticationFilter))]
    [HttpGet]
    public IActionResult SendSMS(string type = "puc")
    {
        var userData = UserCookieHelper.GetUserDataFromCookie(Request);

        ViewBag.Username = userData.UserName;
        ViewBag.Name = userData.Name;
        ViewBag.Branch = userData.Branch;
        ViewBag.Type = type;

        return View(new List<VehicleReminderDto>());
    }

    [HttpPost]
    public async Task<IActionResult> SendSMS(string SearchByDate, string SearchType, string action, string type = "puc")
    {
        var userData = UserCookieHelper.GetUserDataFromCookie(Request);

        ViewBag.Username = userData.UserName;
        ViewBag.Name = userData.Name;
        ViewBag.Branch = userData.Branch;
        ViewBag.SearchDate = SearchByDate;
        ViewBag.SearchType = SearchType ?? "reminder";
        ViewBag.Searched = true;
        ViewBag.Type = type;

        if (string.IsNullOrEmpty(SearchByDate))
        {
            TempData["ErrorMessage"] = "Please select a date to search.";
            return View(new List<VehicleReminderDto>());
        }

        var vehicles = await SearchVehiclesByDateAsync(userData.UserName, SearchByDate, SearchType ?? "reminder", type);

        if (action == "SendSMS" && vehicles.Count > 0)
        {
            return await SendSMSToSearchResults(vehicles, userData.UserName, userData.Branch, type);
        }
        else if (action == "SendWhatsApp" && vehicles.Count > 0)  // ADD THIS
        {
            return await SendWhatsAppToSearchResults(vehicles, userData.UserName, userData.Branch, type);
        }

        return View(vehicles);
    }

    private async Task<IActionResult> SendWhatsAppToSearchResults(List<VehicleReminderDto> vehicles, string username, string branch, string type = "puc")
    {
        var whatsappConfig = _whatsappConfigService.GetWhatsAppConfigByUsername(username);
        if (whatsappConfig == null)
        {
            TempData["ErrorMessage"] = "WhatsApp configuration not found for your account.";
            return RedirectToAction("SendSMS", new { type });
        }

        int successCount = 0;
        int failCount = 0;
        int totalCount = vehicles.Count;
        var lockObj = new object();

        var tasks = new List<Task>();

        foreach (var vehicle in vehicles)
        {
            string mobile = vehicle.MobileNo;
            string vehicleNo = vehicle.VehicleNo;
            string expireDate = vehicle.EndDate;

            var task = Task.Run(async () =>
            {
                try
                {
                    string expiryInfo = type == "insurance"
                        ? $"Insurance {expireDate}"
                        : $"P.U.C {expireDate}";

                    (bool isSuccess, string response, string messageId) = await SendWhatsAppToCustomerAsync(
                        mobile,
                        vehicleNo,
                        expiryInfo,
                        whatsappConfig
                    );

                    string logMessage = $"Template: {whatsappConfig.TemplateName}, Vehicle: {vehicleNo}, Expiry: {expiryInfo}";
                    await LogWhatsAppAsync(username, branch, vehicleNo, mobile, logMessage, type, isSuccess, response, messageId);

                    lock (lockObj)
                    {
                        if (isSuccess) successCount++;
                        else failCount++;
                    }

                    System.Diagnostics.Debug.WriteLine($"{(isSuccess ? "✅" : "❌")} WhatsApp {successCount + failCount}/{totalCount} - {mobile}");
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"❌ Task error for {mobile}: {ex.Message}");
                    lock (lockObj) { failCount++; }
                }
            });

            tasks.Add(task);

            if (tasks.Count >= 50)
            {
                await Task.WhenAll(tasks);
                tasks.Clear();
                await Task.Delay(1000);
            }
        }

        if (tasks.Count > 0)
        {
            await Task.WhenAll(tasks);
        }

        System.Diagnostics.Debug.WriteLine($"🎯 WhatsApp Complete - Total: {totalCount}, Success: {successCount}, Failed: {failCount}");

        string serviceType = type == "insurance" ? "Insurance" : "PUC";
        TempData["SuccessMessage"] = $"{serviceType} WhatsApp sent to {successCount} customer(s)!";
        if (failCount > 0)
        {
            TempData["ErrorMessage"] = $"Failed to send to {failCount} customer(s).";
        }

        return RedirectToAction("SendSMS", new { type });
    }

    private async Task<List<VehicleReminderDto>> SearchVehiclesByDateAsync(string username, string searchDate, string searchType, string type = "puc")
    {
        try
        {
            DateTime parsedDate;
            try
            {
                var parts = searchDate.Split('/');
                parsedDate = new DateTime(int.Parse(parts[2]), int.Parse(parts[1]), int.Parse(parts[0]));
            }
            catch
            {
                System.Diagnostics.Debug.WriteLine($"❌ Invalid date format: {searchDate}");
                return new List<VehicleReminderDto>();
            }

            if (type == "insurance")
            {
                IQueryable<Insurance> query = _context.Insurances
                    .Where(p => p.UserName == username);

                if (searchType == "reminder")
                {
                    query = query.Where(p => p.ReminderDate.Date == parsedDate.Date);
                }
                else if (searchType == "expiry")
                {
                    query = query.Where(p => p.EndDate.Date == parsedDate.Date);
                }
                else if (searchType == "start")
                {
                    query = query.Where(p => p.StartDate.Date == parsedDate.Date);
                }

                var policies = await query
                    .Select(p => new VehicleReminderDto
                    {
                        CustomerId = p.InsuranceId,
                        VehicleNo = p.VehicleNo,
                        MobileNo = p.MobileNo,
                        StartDate = p.StartDate.ToString("dd/MM/yyyy"),
                        Month = p.PolicyTerm.HasValue ? p.PolicyTerm.Value.ToString() : "0",
                        ReminderDate = p.ReminderDate.ToString("dd/MM/yyyy"),
                        EndDate = p.EndDate.ToString("dd/MM/yyyy"),
                        Name = p.OwnerName
                    })
                    .ToListAsync();

                return policies;
            }
            else
            {
                IQueryable<Vehicle> query = _context.Vehicles
                    .Where(v => v.UserName == username);

                if (searchType == "reminder")
                {
                    query = query.Where(v => v.ReminderDate == searchDate);
                }
                else if (searchType == "expiry")
                {
                    query = query.Where(v => v.EndDate == searchDate);
                }
                else if (searchType == "start")
                {
                    query = query.Where(v => v.StartDate == searchDate);
                }

                var vehicles = await query
                    .Select(v => new VehicleReminderDto
                    {
                        CustomerId = v.VehicleId,
                        VehicleNo = v.VehicleNo,
                        MobileNo = v.MobileNo,
                        StartDate = v.StartDate,
                        Month = v.Month,
                        ReminderDate = v.ReminderDate,
                        EndDate = v.EndDate,
                        Name = v.Name
                    })
                    .ToListAsync();

                return vehicles;
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"❌ Error searching vehicles: {ex.Message}");
            return new List<VehicleReminderDto>();
        }
    }

    private async Task<IActionResult> SendSMSToSearchResults(List<VehicleReminderDto> vehicles, string username, string branch, string type = "puc")
    {
        ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;

        var smsConfig = _smsConfigService.GetSmsConfigByUsername(username);
        if (smsConfig == null)
        {
            TempData["ErrorMessage"] = "SMS configuration not found for your account.";
            return RedirectToAction("SendSMS", new { type });
        }

        int successCount = 0;
        int failCount = 0;
        int totalCount = vehicles.Count;
        var lockObj = new object();

        var tasks = new List<Task>();

        foreach (var vehicle in vehicles)
        {
            string mobile = vehicle.MobileNo;
            string vehicleNo = vehicle.VehicleNo;
            string expireDate = vehicle.EndDate;

            var task = Task.Run(async () =>
            {
                try
                {
                    // Build message based on type
                    string message = type == "insurance"
                        ? $"પ્રિય ગ્રાહક તમારો ગાડી નં: {vehicleNo} Insurance {expireDate} ના રોજ પૂર્ણ થાય છે તો આજે જ રિન્યૂ કરાવો. {smsConfig.MessageBody}"
                        : $"પ્રિય ગ્રાહક તમારો ગાડી નં: {vehicleNo} PUC {expireDate} ના રોજ પૂર્ણ થાય છે તો આજે જ રિન્યૂ કરાવો. {smsConfig.MessageBody}";

                    if (string.IsNullOrEmpty(message))
                    {
                        System.Diagnostics.Debug.WriteLine($"⚠️ No message template for {vehicleNo}");
                        lock (lockObj) { failCount++; }
                        return;
                    }

                    var (isSuccess, response) = await SendSMSToCustomerAsync(mobile, message, smsConfig);

                    // Queue log for batch processing
                    _smsLogQueue.QueueLog(new SmsLog
                    {
                        UserName = username,
                        Branch = branch ?? string.Empty,
                        VehicleNo = vehicleNo,
                        MobileNo = mobile,
                        Message = message,
                        SentDate = GetISTDateTime(),
                        IsSuccess = isSuccess,
                        Response = response ?? string.Empty
                    });

                    lock (lockObj)
                    {
                        if (isSuccess) successCount++;
                        else failCount++;
                    }

                    System.Diagnostics.Debug.WriteLine($"{(isSuccess ? "✅" : "❌")} SMS {successCount + failCount}/{totalCount} - {mobile}");
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"❌ Task error for {mobile}: {ex.Message}");
                    lock (lockObj) { failCount++; }
                }
            });

            tasks.Add(task);

            if (tasks.Count >= 50)
            {
                await Task.WhenAll(tasks);
                tasks.Clear();
                await Task.Delay(1000);

                await _smsLogQueue.ProcessQueueAsync();
            }
        }

        if (tasks.Count > 0)
        {
            await Task.WhenAll(tasks);
        }

        await _smsLogQueue.ProcessQueueAsync();

        System.Diagnostics.Debug.WriteLine($"🎯 SMS Complete - Total: {totalCount}, Success: {successCount}, Failed: {failCount}");

        string serviceType = type == "insurance" ? "Insurance" : "PUC";
        TempData["SuccessMessage"] = $"{serviceType} SMS sent to {successCount} customer(s)!";
        if (failCount > 0)
        {
            TempData["ErrorMessage"] = $"Failed to send to {failCount} customer(s).";
        }

        return RedirectToAction("SendSMS", new { type });
    }

    private bool CheckIfSMSSentToday(string username, DateTime today)
    {
        try
        {
            return _context.SmsLog
                .Any(s => s.UserName == username &&
                          s.SentDate.Date == today &&
                          s.IsSuccess);
        }
        catch
        {
            return false;
        }
    }


    private int GetSMSCountToday(string username, DateTime today)
    {
        try
        {
            return _context.SmsLog
                .Where(s => s.UserName == username &&
                           s.SentDate.Date == today &&
                           s.IsSuccess)
                .Count();
        }
        catch
        {
            return 0;
        }
    }


    
    private List<VehicleReminderDto> SearchVehiclesByDate(string tableName, string username, string searchDate, string searchType)
    {
        List<VehicleReminderDto> vehicles = new List<VehicleReminderDto>();

        var userData = UserCookieHelper.GetUserDataFromCookie(Request);

        int clientId = userData.UserId;  

        vehicles = _context.Vehicles
            .AsNoTracking()
            .Where(v => v.ClientId == clientId && v.ReminderDate == searchDate)
            .Select(v => new VehicleReminderDto
            {
                CustomerId = v.VehicleId,
                VehicleNo = v.VehicleNo,
                MobileNo = v.MobileNo,
                StartDate = v.StartDate,
                Month = v.Month,
                ReminderDate = v.ReminderDate,
                EndDate = v.EndDate,
                Name = v.Name
            })
            .ToList();


        return vehicles;
    }


  
    private int GetExpiredVehicleCount()
    {
        int count = 0;
        DateTime today = GetISTDateTime().Date;

        var userData = UserCookieHelper.GetUserDataFromCookie(Request);
        if (userData == null || userData.UserId == 0)
            return 0;

        int clientId = userData.UserId;

        // Using unified Vehicles table and ClientId to filter
        count = _context.Vehicles
            .Where(v => v.ClientId == clientId && ParseDateString(v.EndDate) < today)
            .Count();

        return count;
    }

    private int GetExpiredInsuranceCount()
    {
        int count = 0;
        DateTime today = GetISTDateTime().Date;

        var userData = UserCookieHelper.GetUserDataFromCookie(Request);
        if (userData == null || userData.UserId == 0)
            return 0;

        int clientId = userData.UserId;

        count = _context.Insurances
            .Where(i => i.ClientId == clientId && i.EndDate < today)
            .Count();

        return count;
    }

    private List<VehicleReminderDto> GetVehiclesByReminderDate(DateTime reminderDate)
    {
        List<VehicleReminderDto> vehicles = new List<VehicleReminderDto>();
        string reminderDateStr = reminderDate.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);

        var userData = UserCookieHelper.GetUserDataFromCookie(Request);
        if (userData == null || userData.UserId == 0)
            return vehicles;

        int clientId = userData.UserId;

        vehicles = _context.Vehicles
            .AsNoTracking()
            .Where(v => v.ClientId == clientId && v.ReminderDate == reminderDateStr)
            .Select(v => new VehicleReminderDto
            {
                CustomerId = v.VehicleId,
                MobileNo = v.MobileNo,
                VehicleNo = v.VehicleNo,
                Name = v.Name,
                StartDate = v.StartDate,
                Month = v.Month,
                ReminderDate = v.ReminderDate,
                EndDate = v.EndDate
            })
            .ToList();

        return vehicles;
    }

    private List<InsuranceReminderDto> GetInsurancePoliciesByReminderDate(DateTime reminderDate)
    {
        List<InsuranceReminderDto> policies = new List<InsuranceReminderDto>();

        var userData = UserCookieHelper.GetUserDataFromCookie(Request);
        if (userData == null || userData.UserId == 0)
            return policies;

        int clientId = userData.UserId;

        policies = _context.Insurances
            .AsNoTracking()
            .Where(i => i.ClientId == clientId && i.ReminderDate.Date == reminderDate.Date)
            .Select(p => new InsuranceReminderDto
            {
                InsuranceId = p.InsuranceId,
                VehicleNo = p.VehicleNo,
                OwnerName = p.OwnerName,
                MobileNo = p.MobileNo,
                InsuranceCompany = p.InsuranceCompany,
                PolicyNumber = p.PolicyNumber,
                StartDate = p.StartDate.ToString("dd-MM-yyyy"),
                PolicyTerm = p.PolicyTerm,
                ReminderDate = p.ReminderDate.ToString("dd-MM-yyyy"),
                EndDate = p.EndDate.ToString("dd-MM-yyyy"),
                PremiumAmount = p.PremiumAmount,
                VehicleType = p.VehicleType
            })
            .ToList();

        return policies;
    }
    private DateTime ParseDateString(string dateStr)
    {
        try
        {
            if (string.IsNullOrEmpty(dateStr))
                return DateTime.MinValue;

            var parts = dateStr.Split('/');
            if (parts.Length == 3)
            {
                return new DateTime(int.Parse(parts[2]), int.Parse(parts[1]), int.Parse(parts[0]));
            }
            return DateTime.MinValue;
        }
        catch
        {
            return DateTime.MinValue;
        }
    }

    [ServiceFilter(typeof(AuthenticationFilter))]
    public async Task<IActionResult> SendSMSNow(string type = "puc")
    {
        var userData = UserCookieHelper.GetUserDataFromCookie(Request);
        ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
        DateTime dt = GetISTDateTime();

        int successCount = 0;
        int failCount = 0;
        var lockObj = new object();

        List<Task> tasks = new List<Task>();

        try
        {
            var smsConfig = _smsConfigService.GetSmsConfigByUsername(userData.UserName);

            if (smsConfig == null)
            {
                TempData["ErrorMessage"] = "SMS configuration not found!";
                return RedirectToAction("Dashboard", new { type });
            }

            if (type == "insurance")
            {
                var policies = await _context.Insurances
                    .Where(p => p.UserName == userData.UserName && p.ReminderDate.Date == dt.Date)
                    .ToListAsync();

                if (policies.Count == 0)
                {
                    TempData["ErrorMessage"] = "No insurance policies with reminders due today!";
                    return RedirectToAction("Dashboard", new { type = "insurance" });
                }

                foreach (var policy in policies)
                {
                    string mobileNumber = policy.MobileNo;
                    string vehicleNo = policy.VehicleNo;
                    string expireDate = policy.EndDate.ToString("dd/MM/yyyy");

                    string message = $"પ્રિય ગ્રાહક તમારો ગાડી નં: {vehicleNo} Insurance {expireDate} ના રોજ પૂર્ણ થાય છે તો આજે જ રિન્યૂ કરાવો. {smsConfig.MessageBody}";

                    if (!string.IsNullOrEmpty(message) && !string.IsNullOrEmpty(mobileNumber))
                    {
                        var mobile = mobileNumber;
                        var vehicleNumber = vehicleNo;
                        var msg = message;

                        tasks.Add(Task.Run(async () =>
                        {
                            var (isSuccess, response) = await SendSMSToCustomerAsync(mobile, msg, smsConfig);
                            await LogSMSAsync(userData.UserName, userData.Branch, vehicleNumber, mobile, msg, isSuccess, response);

                            lock (lockObj)
                            {
                                if (isSuccess) successCount++;
                                else failCount++;
                            }
                        }));
                    }

                    if (tasks.Count >= 50)
                    {
                        await Task.WhenAll(tasks);
                        tasks.Clear();
                        await Task.Delay(1000);
                    }
                }
            }
            else
            {
                string todayDate = dt.Date.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
                var vehicles = await _context.Vehicles
                    .Where(v => v.UserName == userData.UserName && v.ReminderDate == todayDate)
                    .ToListAsync();

                if (vehicles.Count == 0)
                {
                    TempData["ErrorMessage"] = "No vehicles with reminders due today!";
                    return RedirectToAction("Dashboard");
                }

                foreach (var vehicle in vehicles)
                {
                    string mobileNumber = vehicle.MobileNo;
                    string vehicleNo = vehicle.VehicleNo;
                    string expireDate = vehicle.EndDate;

                    string message = $"પ્રિય ગ્રાહક તમારો ગાડી નં: {vehicleNo} PUC {expireDate} ના રોજ પૂર્ણ થાય છે તો આજે જ રિન્યૂ કરાવો. {smsConfig.MessageBody}";

                    if (!string.IsNullOrEmpty(message) && !string.IsNullOrEmpty(mobileNumber))
                    {
                        var mobile = mobileNumber;
                        var vehicleNumber = vehicleNo;
                        var msg = message;

                        tasks.Add(Task.Run(async () =>
                        {
                            var (isSuccess, response) = await SendSMSToCustomerAsync(mobile, msg, smsConfig);
                            await LogSMSAsync(userData.UserName, userData.Branch, vehicleNumber, mobile, msg, isSuccess, response);

                            lock (lockObj)
                            {
                                if (isSuccess) successCount++;
                                else failCount++;
                            }
                        }));
                    }

                    if (tasks.Count >= 50)
                    {
                        await Task.WhenAll(tasks);
                        tasks.Clear();
                        await Task.Delay(1000);
                    }
                }
            }

            if (tasks.Count > 0)
            {
                await Task.WhenAll(tasks);
            }

            if (type == "insurance")
            {
                TempData["SuccessMessage"] = $"Insurance SMS sent to {successCount} customer(s)!";
            }
            else
            {
                TempData["SuccessMessage"] = $"PUC SMS sent to {successCount} customer(s)!";
            }

            if (failCount > 0)
            {
                TempData["ErrorMessage"] = $"Failed to send to {failCount} customer(s). <a href='/Home/FailedSMS?type={type}'>View Failed SMS</a>";
            }

            return RedirectToAction("Dashboard", new { type });
        }
        catch (Exception ex)
        {
            TempData["ErrorMessage"] = $"Error sending SMS: {ex.Message}";
            return RedirectToAction("Dashboard", new { type });
        }
    }


    private async Task LogSMSAsync(string username, string branch, string vehicleNo, string mobileNo, string message, bool isSuccess, string response)
    {
        for (int attempt = 1; attempt <= 3; attempt++)
        {
            try
            {
                var smsLog = new SmsLog
                {
                    UserName = username,
                    Branch = branch ?? "",
                    VehicleNo = vehicleNo,
                    MobileNo = mobileNo,
                    Message = message,
                    SentDate = GetISTDateTime(),
                    IsSuccess = isSuccess,
                    Response = response ?? ""
                };

                await _context.SmsLog.AddAsync(smsLog);
                await _context.SaveChangesAsync();
                break;
            }
            catch (Exception ex)
            {
                if (attempt == 3)
                {
                    System.Diagnostics.Debug.WriteLine($"❌ Failed to log SMS for {mobileNo}: {ex.Message}");
                }
                else
                {
                    await Task.Delay(500);
                }
            }
        }
    }

    private async Task<(bool isSuccess, string response)> SendSMSToCustomerAsync(string mobileNumber, string message, SmsConfig smsConfig)
    {
        try
        {
            if (string.IsNullOrEmpty(mobileNumber) || mobileNumber.Length != 10)
            {
                return (false, "Invalid mobile number");
            }

            string requestUrl = smsConfig.ApiUrl;

            string postData = $"username={smsConfig.Username}" +
                             $"&password={smsConfig.Password}" +
                             $"&unicode=YES" +
                             $"&from={smsConfig.SenderId}" +
                             $"&to={mobileNumber}" +
                             $"&dltContentId={smsConfig.TempId}" +
                             $"&text={Uri.EscapeDataString(message)}";

            if (!requestUrl.Contains("?"))
                requestUrl += "?";

            requestUrl += postData;

            var request = (HttpWebRequest)WebRequest.Create(requestUrl);
            request.Method = "GET";
            request.Timeout = 30000;
            request.ReadWriteTimeout = 30000;

            using (HttpWebResponse webResponse = (HttpWebResponse)await request.GetResponseAsync())
            using (StreamReader reader = new StreamReader(webResponse.GetResponseStream()))
            {
                string responseString = await reader.ReadToEndAsync();
                bool isSuccess = responseString.ToLower().Contains("success") ||
                                 responseString.ToLower().Contains("sent") ||
                                 webResponse.StatusCode == HttpStatusCode.OK;
                return (isSuccess, responseString);
            }
        }
        catch (WebException wex) when (wex.Status == WebExceptionStatus.Timeout)
        {
            return (false, "The operation has timed out.");
        }
        catch (WebException wex)
        {
            string errorMsg = $"WebException: {wex.Message}";
            if (wex.Response is HttpWebResponse errorResponse)
            {
                using (var reader = new StreamReader(errorResponse.GetResponseStream()))
                {
                    string errorBody = await reader.ReadToEndAsync();
                    errorMsg += $" - Response: {errorBody}";
                }
            }
            return (false, errorMsg);
        }
        catch (Exception ex)
        {
            return (false, $"Error: {ex.Message}");
        }
    }

    [ServiceFilter(typeof(AuthenticationFilter))]
    public async Task<IActionResult> FailedSMS(string type = "puc")
    {
        var userData = UserCookieHelper.GetUserDataFromCookie(Request);
        DateTime today = GetISTDateTime().Date;

        var failedSms = await _context.SmsLog
            .Where(s => s.UserName == userData.UserName
                        && !s.IsSuccess
                        && s.SentDate >= today)
            .OrderByDescending(s => s.SentDate)
            .ToListAsync();

        ViewBag.FailedCount = failedSms.Count;
        ViewBag.Type = type;
        ViewBag.UserName = userData.UserName;
        ViewBag.Branch = userData.Branch;

        return View(failedSms);
    }

    [HttpPost]
    public async Task<IActionResult> ResendFailedSMS(string type = "puc")
    {
        var userData = UserCookieHelper.GetUserDataFromCookie(Request);
        ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;

        DateTime today = GetISTDateTime().Date;
        int successCount = 0;
        int failCount = 0;
        var counterLock = new object();

        var failedMessages = await _context.SmsLog
            .Where(s => s.UserName == userData.UserName
                        && !s.IsSuccess
                        && s.SentDate >= today)
            .ToListAsync();

        if (failedMessages.Count == 0)
        {
            TempData["ErrorMessage"] = "No failed SMS to resend!";
            return RedirectToAction("Dashboard", new { type });
        }

        var smsConfig = _smsConfigService.GetSmsConfigByUsername(userData.UserName);

        if (smsConfig == null)
        {
            TempData["ErrorMessage"] = "SMS configuration not found!";
            return RedirectToAction("FailedSMS", new { type });
        }

        List<Task> tasks = new List<Task>();

        foreach (var failedRecord in failedMessages)
        {
            var record = failedRecord;

            tasks.Add(Task.Run(async () =>
            {
                var (isSuccess, response) = await SendSMSToCustomerAsync(
                    record.MobileNo,
                    record.Message,
                    smsConfig
                );

                await UpdateSmsLogAsync(record.Id, isSuccess, response);

                lock (counterLock)
                {
                    if (isSuccess) successCount++;
                    else failCount++;
                }
            }));

            if (tasks.Count >= 50)
            {
                await Task.WhenAll(tasks);
                tasks.Clear();
                await Task.Delay(1000);
            }
        }

        if (tasks.Count > 0)
        {
            await Task.WhenAll(tasks);
        }

        TempData["SuccessMessage"] = $"SMS retry complete! {successCount} successful, {failCount} failed.";

        return RedirectToAction("FailedSMS", new { type });
    }

    private async Task UpdateSmsLogAsync(int logId, bool isSuccess, string response)
    {
        try
        {
            var logRecord = await _context.SmsLog.FindAsync(logId);
            if (logRecord != null)
            {
                logRecord.IsSuccess = isSuccess;
                logRecord.Response = response;
                logRecord.SentDate = GetISTDateTime();
                await _context.SaveChangesAsync();
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"❌ Failed to update SMS log {logId}: {ex.Message}");
        }
    }

    [ServiceFilter(typeof(AuthenticationFilter))]
    public async Task<IActionResult> SendWhatsAppNow(string type = "puc")
    {
        var userData = UserCookieHelper.GetUserDataFromCookie(Request);
        DateTime dt = GetISTDateTime();

        int successCount = 0;
        int failCount = 0;
        var lockObj = new object();

        List<Task> tasks = new List<Task>();

        try
        {
            var whatsappConfig = _whatsappConfigService.GetWhatsAppConfigByUsername(userData.UserName);

            if (whatsappConfig == null)
            {
                TempData["ErrorMessage"] = "WhatsApp configuration not found!";
                return RedirectToAction("Dashboard", new { type });
            }

            if (type == "insurance")
            {
                var policies = await _context.Insurances
                    .Where(p => p.UserName == userData.UserName && p.ReminderDate.Date == dt.Date)
                    .ToListAsync();

                if (policies.Count == 0)
                {
                    TempData["ErrorMessage"] = "No insurance policies with reminders due today!";
                    return RedirectToAction("Dashboard", new { type = "insurance" });
                }

                foreach (var policy in policies)
                {
                    string mobileNumber = policy.MobileNo;
                    string vehicleNo = policy.VehicleNo;
                    string expireDate = policy.EndDate.ToString("dd/MM/yyyy");

                    if (!string.IsNullOrEmpty(mobileNumber))
                    {
                        var mobile = mobileNumber;
                        var vehicleNumber = vehicleNo;
                        var expiryInfo = $"Insurance {expireDate}";

                        tasks.Add(Task.Run(async () =>
                        {
                            (bool isSuccess, string response, string messageId) = await SendWhatsAppToCustomerAsync(
                                mobile,
                                vehicleNumber,
                                expiryInfo,
                                whatsappConfig
                            );

                            string logMessage = $"Template: {whatsappConfig.TemplateName}, Vehicle: {vehicleNumber}, Expiry: {expiryInfo}";
                            await LogWhatsAppAsync(userData.UserName, userData.Branch, vehicleNumber, mobile, logMessage, "insurance", isSuccess, response, messageId);

                            lock (lockObj)
                            {
                                if (isSuccess) successCount++;
                                else failCount++;
                            }
                        }));
                    }

                    if (tasks.Count >= 50)
                    {
                        await Task.WhenAll(tasks);
                        tasks.Clear();
                        await Task.Delay(1000);
                    }
                }
            }
            else
            {
                string todayDate = dt.Date.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
                var vehicles = await _context.Vehicles
                    .Where(v => v.UserName == userData.UserName && v.ReminderDate == todayDate)
                    .ToListAsync();

                if (vehicles.Count == 0)
                {
                    TempData["ErrorMessage"] = "No vehicles with reminders due today!";
                    return RedirectToAction("Dashboard");
                }

                foreach (var vehicle in vehicles)
                {
                    string mobileNumber = vehicle.MobileNo;
                    string vehicleNo = vehicle.VehicleNo;
                    string expireDate = vehicle.EndDate;

                    if (!string.IsNullOrEmpty(mobileNumber))
                    {
                        var mobile = mobileNumber;
                        var vehicleNumber = vehicleNo;
                        var expiryInfo = $"P.U.C {expireDate}";

                        tasks.Add(Task.Run(async () =>
                        {
                            (bool isSuccess, string response, string messageId) = await SendWhatsAppToCustomerAsync(
                                mobile,
                                vehicleNumber,
                                expiryInfo,
                                whatsappConfig
                            );

                            string logMessage = $"Template: {whatsappConfig.TemplateName}, Vehicle: {vehicleNumber}, Expiry: {expiryInfo}";
                            await LogWhatsAppAsync(userData.UserName, userData.Branch, vehicleNumber, mobile, logMessage, "puc", isSuccess, response, messageId);

                            lock (lockObj)
                            {
                                if (isSuccess) successCount++;
                                else failCount++;
                            }
                        }));
                    }

                    if (tasks.Count >= 50)
                    {
                        await Task.WhenAll(tasks);
                        tasks.Clear();
                        await Task.Delay(1000);
                    }
                }
            }

            if (tasks.Count > 0)
            {
                await Task.WhenAll(tasks);
            }

            if (type == "insurance")
            {
                TempData["SuccessMessage"] = $"Insurance WhatsApp sent to {successCount} customer(s)!";
            }
            else
            {
                TempData["SuccessMessage"] = $"PUC WhatsApp sent to {successCount} customer(s)!";
            }

            if (failCount > 0)
            {
                TempData["ErrorMessage"] = $"Failed to send to {failCount} customer(s). <a href='/Home/FailedWhatsApp?type={type}'>View Failed WhatsApp</a>";
            }

            return RedirectToAction("Dashboard", new { type });
        }
        catch (Exception ex)
        {
            TempData["ErrorMessage"] = $"Error sending WhatsApp: {ex.Message}";
            return RedirectToAction("Dashboard", new { type });
        }
    }

    private string BuildWhatsAppMessage(string vehicleNo, string expiryInfo, string footer)
    {
        return $@"YOUR VEHICLE NUMBER: {vehicleNo}

તમારી ગાડી નું {expiryInfo} ના રોજ પૂરું થશે. આ એડવાન્સ મેસેજ છે. RENEW કરાવો અને દંડ થી બચો 🙏

ગાડી ફરજીયાત લાવવાની રહેશે.
બધું લખેલું હોવાથી ફોન કરશો નહી.

બહારગામ જતા પહેલા P.U.C. તથા વીમા RENEW કરાવો. તમારો કિંમતી સમય બચાવો.

ટેસ્ટ પ્રક્રિયા: એક્ઝોસ્ટ પાઇપમાં સેન્સર મૂકી પ્રદૂષકોનું સ્તર માપવામાં આવે છે. મર્યાદામાં હોય તો સર્ટિફિકેટ મળે છે.

Bike દંડ: ₹500/-
Car દંડ: ₹1000/-

તમામ ગાડી ના 3rd પાર્ટી વીમા અહીં થાય છે.

તારીખ ચેક કરો: https://play.google.com/store/apps/details?id=com.nic.mparivahan

શક્ય હોય તો ઓનલાઇન પેમેન્ટ કરો.

Office timing:
સવારે 9 થી 1:30
બપોરે 3:15 થી 8:30

{footer}";
    }

    private async Task<(bool isSuccess, string response, string messageId)> SendWhatsAppToCustomerAsync(
    string mobileNumber,
    string vehicleNo,
    string expiryInfo,
    WhatsAppConfig config)
    {
        try
        {
            if (string.IsNullOrEmpty(mobileNumber) || mobileNumber.Length != 10)
            {
                return (false, "Invalid mobile number", null);
            }

            string formattedMobile = mobileNumber.StartsWith("91") ? mobileNumber : "91" + mobileNumber;

            var requestBody = new
            {
                messaging_product = "whatsapp",
                to = formattedMobile,
                type = "template",
                template = new
                {
                    name = config.TemplateName,
                    language = new
                    {
                        code = config.LanguageCode,
                        policy = "deterministic"
                    },
                    components = new[]
                    {
                    new
                    {
                        type = "BODY",
                        parameters = new[]
                        {
                            new { type = "text", text = vehicleNo },           // {{1}} = Vehicle Number
                            new { type = "text", text = expiryInfo }           // {{2}} = P.U.C 05-12-2025 or Insurance 05-12-2025
                        }
                    }
                }
                }
            };

            using (var httpClient = new HttpClient())
            {
                httpClient.Timeout = TimeSpan.FromSeconds(30);
                httpClient.DefaultRequestHeaders.Add("Key", config.ApiKey);
                httpClient.DefaultRequestHeaders.Add("wabaNumber", config.WabaNumber);

                if (!string.IsNullOrEmpty(config.WorkflowId))
                    httpClient.DefaultRequestHeaders.Add("workflowId", config.WorkflowId);

                if (!string.IsNullOrEmpty(config.CampaignId))
                    httpClient.DefaultRequestHeaders.Add("campaignId", config.CampaignId);

                var jsonContent = JsonSerializer.Serialize(requestBody);

                // Debug log
                System.Diagnostics.Debug.WriteLine($"📤 WhatsApp Request Body: {jsonContent}");

                var content = new StringContent(jsonContent, Encoding.UTF8, "application/json");

                var httpResponse = await httpClient.PostAsync(config.ApiUrl, content);
                string responseString = await httpResponse.Content.ReadAsStringAsync();

                System.Diagnostics.Debug.WriteLine($"📥 WhatsApp Response: {responseString}");

                bool isSuccess = httpResponse.IsSuccessStatusCode;
                string messageId = null;

                if (isSuccess)
                {
                    try
                    {
                        using (JsonDocument doc = JsonDocument.Parse(responseString))
                        {
                            if (doc.RootElement.TryGetProperty("messages", out JsonElement messages))
                            {
                                if (messages.GetArrayLength() > 0)
                                {
                                    var firstMessage = messages[0];
                                    if (firstMessage.TryGetProperty("id", out JsonElement idElement))
                                    {
                                        messageId = idElement.GetString();
                                    }
                                }
                            }
                        }
                    }
                    catch { }
                }

                return (isSuccess, responseString, messageId);
            }
        }
        catch (TaskCanceledException)
        {
            return (false, "Request timeout", null);
        }
        catch (Exception ex)
        {
            return (false, $"Error: {ex.Message}", null);
        }
    }

    private async Task LogWhatsAppAsync(string username, string branch, string vehicleNo, string mobileNo, string message, string messageType, bool isSuccess, string response, string messageId)
    {
        for (int attempt = 1; attempt <= 3; attempt++)
        {
            try
            {
                var log = new WhatsAppMessageLog
                {
                    UserName = username,
                    Branch = branch ?? "",
                    VehicleNo = vehicleNo,
                    MobileNo = mobileNo,
                    MessageType = messageType,
                    MessageBody = message,
                    SentDate = GetISTDateTime(),
                    IsSuccess = isSuccess,
                    Response = response ?? "",
                    MessageId = messageId
                };

                await _context.WhatsAppMessageLog.AddAsync(log);
                await _context.SaveChangesAsync();
                break;
            }
            catch (Exception ex)
            {
                if (attempt == 3)
                {
                    System.Diagnostics.Debug.WriteLine($"❌ Failed to log WhatsApp for {mobileNo}: {ex.Message}");
                }
                else
                {
                    await Task.Delay(500);
                }
            }
        }
    }

    [ServiceFilter(typeof(AuthenticationFilter))]
    public async Task<IActionResult> FailedWhatsApp(string type = "puc")
    {
        var userData = UserCookieHelper.GetUserDataFromCookie(Request);
        DateTime today = GetISTDateTime().Date;

        var failedMessages = await _context.WhatsAppMessageLog
            .Where(s => s.UserName == userData.UserName
                        && !s.IsSuccess
                        && s.SentDate >= today)
            .OrderByDescending(s => s.SentDate)
            .ToListAsync();

        ViewBag.FailedCount = failedMessages.Count;
        ViewBag.Type = type;
        ViewBag.UserName = userData.UserName;
        ViewBag.Branch = userData.Branch;

        return View(failedMessages);
    }

    [HttpPost]
    public async Task<IActionResult> ResendFailedWhatsApp(string type = "puc")
    {
        var userData = UserCookieHelper.GetUserDataFromCookie(Request);
        DateTime today = GetISTDateTime().Date;
        int successCount = 0;
        int failCount = 0;
        var counterLock = new object();

        var failedMessages = await _context.WhatsAppMessageLog
            .Where(s => s.UserName == userData.UserName
                        && !s.IsSuccess
                        && s.SentDate >= today)
            .ToListAsync();

        if (failedMessages.Count == 0)
        {
            TempData["ErrorMessage"] = "No failed WhatsApp messages to resend!";
            return RedirectToAction("Dashboard", new { type });
        }

        var whatsappConfig = _whatsappConfigService.GetWhatsAppConfigByUsername(userData.UserName);

        if (whatsappConfig == null)
        {
            TempData["ErrorMessage"] = "WhatsApp configuration not found!";
            return RedirectToAction("FailedWhatsApp", new { type });
        }

        List<Task> tasks = new List<Task>();

        foreach (var failedRecord in failedMessages)
        {
            var record = failedRecord;

            tasks.Add(Task.Run(async () =>
            {
                try
                {
                    // Parse the log message to extract vehicle number and expiry info
                    // Log format: "Template: sfor, Vehicle: GJ01AA1234, Expiry: P.U.C 05-12-2025"
                    string vehicleNo = record.VehicleNo;
                    string expiryInfo = ExtractExpiryInfo(record.MessageBody, record.MessageType);

                    (bool isSuccess, string response, string messageId) = await SendWhatsAppToCustomerAsync(
                        record.MobileNo,
                        vehicleNo,
                        expiryInfo,
                        whatsappConfig
                    );

                    await UpdateWhatsAppLogAsync(record.Id, isSuccess, response, messageId);

                    lock (counterLock)
                    {
                        if (isSuccess) successCount++;
                        else failCount++;
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"❌ Resend error for {record.MobileNo}: {ex.Message}");
                    lock (counterLock) { failCount++; }
                }
            }));

            if (tasks.Count >= 50)
            {
                await Task.WhenAll(tasks);
                tasks.Clear();
                await Task.Delay(1000);
            }
        }

        if (tasks.Count > 0)
        {
            await Task.WhenAll(tasks);
        }

        TempData["SuccessMessage"] = $"WhatsApp retry complete! {successCount} successful, {failCount} failed.";

        return RedirectToAction("FailedWhatsApp", new { type });
    }

    // Helper method to extract expiry info from log
    private string ExtractExpiryInfo(string messageBody, string messageType)
    {
        try
        {
            // Try to extract from log message
            if (messageBody.Contains("Expiry:"))
            {
                var parts = messageBody.Split("Expiry:");
                if (parts.Length > 1)
                {
                    return parts[1].Trim();
                }
            }
        }
        catch { }

        // Fallback: return generic expiry based on type
        return messageType == "insurance" ? "Insurance Expiring Soon" : "P.U.C Expiring Soon";
    }


    private async Task UpdateWhatsAppLogAsync(int logId, bool isSuccess, string response, string messageId)
    {
        try
        {
            var logRecord = await _context.WhatsAppMessageLog.FindAsync(logId);
            if (logRecord != null)
            {
                logRecord.IsSuccess = isSuccess;
                logRecord.Response = response;
                logRecord.MessageId = messageId;
                logRecord.SentDate = GetISTDateTime();
                await _context.SaveChangesAsync();
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"❌ Failed to update WhatsApp log {logId}: {ex.Message}");
        }
    }

}
