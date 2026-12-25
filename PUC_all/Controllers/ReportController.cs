using Azure.Core;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PUC.Filters;
using PUC_all.Helper;
using PUC_all.Models;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace PUC.Controllers
{
    public class ReportController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ReportController(ApplicationDbContext context)
        {
            _context = context;
        }

        [ServiceFilter(typeof(AuthenticationFilter))]
        [HttpGet]
        public IActionResult Index()
        {
            var userData = UserCookieHelper.GetUserDataFromCookie(Request);
            ViewBag.Username = userData.UserName;
            ViewBag.Name = userData.Name;
            ViewBag.Branch = userData.Branch;
            return View();
        }

        [ServiceFilter(typeof(AuthenticationFilter))]
        [HttpGet]
        public IActionResult ExpiredVehicles()
        {
            var userData = UserCookieHelper.GetUserDataFromCookie(Request);
            ViewBag.Username = userData.UserName;
            ViewBag.Name = userData.Name;
            ViewBag.Branch = userData.Branch;

            var expiredVehicles = GetExpiredVehicles(userData.UserId);

            return View(expiredVehicles);
        }

        [ServiceFilter(typeof(AuthenticationFilter))]
        [HttpGet]
        public IActionResult SmsLogs()
        {
            var userData = UserCookieHelper.GetUserDataFromCookie(Request);
            ViewBag.Username = userData.UserName;
            ViewBag.Name = userData.Name;
            ViewBag.Branch = userData.Branch;
            return View();
        }

        [HttpPost]
        public JsonResult GetSmsLogsAjax(string fromDate, string toDate, string logType = "sms")  // Add logType parameter
        {
            try
            {
                var userData = UserCookieHelper.GetUserDataFromCookie(Request);
                if (string.IsNullOrEmpty(userData.UserName))
                {
                    return Json(new { success = false, message = "Session expired. Please login again." });
                }

                System.Diagnostics.Debug.WriteLine($"📅 {logType.ToUpper()} Log Search - From: {fromDate}, To: {toDate}");

                if (logType == "whatsapp")
                {
                    var query = _context.WhatsAppMessageLog
                        .Where(l => l.UserName == userData.UserName)
                        .AsNoTracking();

                    // Apply date filters
                    if (string.IsNullOrEmpty(fromDate) && string.IsNullOrEmpty(toDate))
                    {
                        var today = DateTime.Now.Date;
                        query = query.Where(l => l.SentDate.Date == today);
                    }
                    else
                    {
                        if (!string.IsNullOrEmpty(fromDate))
                        {
                            if (DateTime.TryParseExact(fromDate, "dd/MM/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime parsedFromDate))
                            {
                                query = query.Where(l => l.SentDate.Date >= parsedFromDate.Date);
                            }
                        }

                        if (!string.IsNullOrEmpty(toDate))
                        {
                            if (DateTime.TryParseExact(toDate, "dd/MM/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime parsedToDate))
                            {
                                query = query.Where(l => l.SentDate.Date <= parsedToDate.Date);
                            }
                        }
                    }

                    var whatsappLogs = query
                        .OrderByDescending(l => l.SentDate)
                        .Take(1000)
                        .Select(l => new
                        {
                            SentDate = l.SentDate.ToString("yyyy-MM-ddTHH:mm:ss"),
                            l.VehicleNo,
                            l.MobileNo,
                            Message = l.MessageBody,
                            l.IsSuccess
                        })
                        .ToList();

                    return Json(new
                    {
                        success = true,
                        logs = whatsappLogs,
                        stats = new
                        {
                            successCount = whatsappLogs.Count(l => l.IsSuccess),
                            failedCount = whatsappLogs.Count(l => !l.IsSuccess),
                            totalCount = whatsappLogs.Count
                        }
                    });
                }
                else  // SMS logs
                {
                    var query = _context.SmsLog
                        .Where(l => l.UserName == userData.UserName)
                        .AsNoTracking();

                    // Apply date filters (existing code)
                    if (string.IsNullOrEmpty(fromDate) && string.IsNullOrEmpty(toDate))
                    {
                        var today = DateTime.Now.Date;
                        query = query.Where(l => l.SentDate.Date == today);
                    }
                    else
                    {
                        if (!string.IsNullOrEmpty(fromDate))
                        {
                            if (DateTime.TryParseExact(fromDate, "dd/MM/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime parsedFromDate))
                            {
                                query = query.Where(l => l.SentDate.Date >= parsedFromDate.Date);
                            }
                        }

                        if (!string.IsNullOrEmpty(toDate))
                        {
                            if (DateTime.TryParseExact(toDate, "dd/MM/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime parsedToDate))
                            {
                                query = query.Where(l => l.SentDate.Date <= parsedToDate.Date);
                            }
                        }
                    }

                    var logs = query
                        .OrderByDescending(l => l.SentDate)
                        .Take(1000)
                        .Select(l => new
                        {
                            SentDate = l.SentDate.ToString("yyyy-MM-ddTHH:mm:ss"),
                            l.VehicleNo,
                            l.MobileNo,
                            l.Message,
                            l.IsSuccess
                        })
                        .ToList();

                    return Json(new
                    {
                        success = true,
                        logs,
                        stats = new
                        {
                            successCount = logs.Count(l => l.IsSuccess),
                            failedCount = logs.Count(l => !l.IsSuccess),
                            totalCount = logs.Count
                        }
                    });
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"❌ GetSmsLogsAjax Error: {ex.Message}");
                return Json(new { success = false, message = "Error loading logs: " + ex.Message });
            }
        }



        [ServiceFilter(typeof(AuthenticationFilter))]
        [HttpGet]
        public IActionResult ExpiredInsurance()
        {
            var userData = UserCookieHelper.GetUserDataFromCookie(Request);
            ViewBag.Username = userData.UserName;
            ViewBag.Name = userData.Name;
            ViewBag.Branch = userData.Branch;

            var expiredPolicies = GetExpiredInsurance(userData.UserId);

            return View(expiredPolicies);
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
        private List<object> GetExpiredVehicles(int clientId)
        {
            DateTime today = GetISTDateTime().Date;

            var vehicles = _context.Vehicles
                .Where(v => v.ClientId == clientId)
                .AsEnumerable()
                .Where(v =>
                {
                    try
                    {
                        DateTime endDate = DateTime.ParseExact(v.EndDate, "dd/MM/yyyy", CultureInfo.InvariantCulture);
                        return endDate.Date < today;
                    }
                    catch
                    {
                        return false;
                    }
                })
                .OrderBy(v =>
                {
                    try
                    {
                        return DateTime.ParseExact(v.EndDate, "dd/MM/yyyy", CultureInfo.InvariantCulture);
                    }
                    catch
                    {
                        return DateTime.MaxValue;
                    }
                })
                .Select(v => new
                {
                    CustomerId = v.VehicleId,
                    v.VehicleNo,
                    v.MobileNo,
                    StartDate = v.StartDate,
                    Month = v.Month,
                    ReminderDate = v.ReminderDate,
                    EndDate = v.EndDate,
                    DaysOverdue = CalculateDaysOverdue(v.EndDate, today)
                })
                .ToList<object>();

            return vehicles;
        }

        private List<object> GetExpiredInsurance(int clientId)
        {
            DateTime today = GetISTDateTime().Date;

            var policies = _context.Insurances
                .Where(p => p.ClientId == clientId && p.EndDate.Date < today)
                .OrderBy(p => p.EndDate)
                .Select(p => new
                {
                    p.InsuranceId,
                    p.VehicleNo,
                    p.OwnerName,
                    p.MobileNo,
                    p.InsuranceCompany,
                    p.PolicyNumber,
                    p.VehicleType,
                    StartDate = p.StartDate.ToString("dd-MM-yyyy"),
                    p.PolicyTerm,
                    ReminderDate = p.ReminderDate.ToString("dd-MM-yyyy"),
                    EndDate = p.EndDate.ToString("dd-MM-yyyy"),
                    p.PremiumAmount,
                    DaysOverdue = (today - p.EndDate.Date).Days
                })
                .ToList<object>();

            return policies;
        }

        private int CalculateDaysOverdue(string endDateStr, DateTime today)
        {
            try
            {
                DateTime endDate = DateTime.ParseExact(endDateStr, "dd/MM/yyyy", CultureInfo.InvariantCulture);
                return (today - endDate.Date).Days;
            }
            catch
            {
                return 0;
            }
        }
    }
}
