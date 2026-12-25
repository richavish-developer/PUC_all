using Azure.Core;
using Microsoft.AspNetCore.Mvc;
using PUC.Filters;
using PUC_all.Helper;
using PUC_all.Models;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace PUC.Controllers
{
    public class InsuranceController : Controller
    {
        private readonly ApplicationDbContext _context;

        public InsuranceController(ApplicationDbContext context)
        {
            _context = context;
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
        [ServiceFilter(typeof(AuthenticationFilter))]
        public IActionResult Index()
        {
            var userData = UserCookieHelper.GetUserDataFromCookie(Request);

            ViewBag.Username = userData.UserName;
            ViewBag.Name = userData.Name;
            ViewBag.Branch = userData.Branch;

            var policies = GetAllPolicies(userData.UserId);
            return View(policies);
        }

        [ServiceFilter(typeof(AuthenticationFilter))]
        [HttpGet]
        public IActionResult Create()
        {
            var userData = UserCookieHelper.GetUserDataFromCookie(Request);

            ViewBag.Username = userData.UserName;
            ViewBag.Name = userData.Name;
            ViewBag.Branch = userData.Branch;
            ViewBag.TodayDate = GetISTDateTime().ToString("dd-MM-yyyy");

            var todayPolicies = GetTodayPolicies(userData.UserId);
            ViewBag.TodayPolicies = todayPolicies;

            return View();
        }

        [HttpPost]
        public IActionResult Create(string VehicleNo, string OwnerName, string MobileNo, string InsuranceCompany,
            string PolicyNumber, DateTime StartDate, int PolicyTerm, DateTime ReminderDate, DateTime EndDate,
            decimal PremiumAmount, string VehicleType, string ActionType)
        {
            var userData = UserCookieHelper.GetUserDataFromCookie(Request);

            try
            {
                if (ActionType == "Add")
                {
                    AddNewPolicy(userData.UserId, VehicleNo, OwnerName, MobileNo, InsuranceCompany, PolicyNumber,
                        StartDate, PolicyTerm, ReminderDate, EndDate, PremiumAmount, VehicleType, userData.UserName, userData.Branch);
                    TempData["SuccessMessage"] = "Insurance policy added successfully!";
                }
                else if (ActionType == "Renew")
                {
                    RenewPolicy(userData.UserId, VehicleNo, OwnerName, MobileNo, InsuranceCompany, PolicyNumber,
                        StartDate, PolicyTerm, ReminderDate, EndDate, PremiumAmount, VehicleType, userData.UserName);
                    TempData["SuccessMessage"] = "Insurance policy renewed successfully!";
                }

                return RedirectToAction("Create");
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Error: " + ex.Message;
                return RedirectToAction("Create");
            }
        }

        [HttpGet]
        [ServiceFilter(typeof(AuthenticationFilter))]
        public JsonResult Edit(int id)
        {
            var userData = UserCookieHelper.GetUserDataFromCookie(Request);

            var policy = GetPolicyById(userData.UserId, id);

            if (policy != null)
            {
                return Json(new { success = true, policy = policy });
            }

            return Json(new { success = false, message = "Policy not found" });
        }

        [HttpPost]
        public IActionResult EditPolicy(int InsuranceId, string VehicleNo, string OwnerName, string MobileNo,
            string InsuranceCompany, string PolicyNumber, DateTime StartDate, int PolicyTerm,
            DateTime ReminderDate, DateTime EndDate, decimal PremiumAmount, string VehicleType)
        {
            var userData = UserCookieHelper.GetUserDataFromCookie(Request);

            try
            {
                UpdatePolicy(userData.UserId, InsuranceId, VehicleNo, OwnerName, MobileNo, InsuranceCompany,
                    PolicyNumber, StartDate, PolicyTerm, ReminderDate, EndDate, PremiumAmount, VehicleType, userData.UserName);

                TempData["SuccessMessage"] = "Insurance policy updated successfully!";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Error updating policy: " + ex.Message;
            }

            return RedirectToAction("Index");
        }

        [HttpPost]
        public JsonResult Delete(int id)
        {
            var userData = UserCookieHelper.GetUserDataFromCookie(Request);

            try
            {
                DeletePolicy(userData.UserId, id);
                return Json(new { success = true, message = "Insurance policy deleted successfully" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Error: " + ex.Message });
            }
        }

        [HttpPost]
        public JsonResult CheckPolicy(string vehicleNo)
        {
            var userData = UserCookieHelper.GetUserDataFromCookie(Request);

            if (string.IsNullOrEmpty(vehicleNo))
                return Json(new { exists = false });

            var policy = GetPolicyByVehicleNumber(userData.UserId, vehicleNo);

            if (policy != null)
            {
                return Json(new
                {
                    exists = true,
                    insuranceId = ((dynamic)policy).InsuranceId,
                    ownerName = ((dynamic)policy).OwnerName,
                    mobileNo = ((dynamic)policy).MobileNo,
                    insuranceCompany = ((dynamic)policy).InsuranceCompany,
                    policyNumber = ((dynamic)policy).PolicyNumber,
                    premiumAmount = ((dynamic)policy).PremiumAmount,
                    vehicleType = ((dynamic)policy).VehicleType
                });
            }

            return Json(new { exists = false });
        }

        private List<object> GetAllPolicies(int clientId)
        {
            return _context.Insurances
                .Where(p => p.ClientId == clientId)
                .OrderByDescending(p => p.CreatedDate)
                .Select(p => new
                {
                    p.InsuranceId,
                    p.VehicleNo,
                    p.OwnerName,
                    p.MobileNo,
                    p.InsuranceCompany,
                    p.PolicyNumber,
                    StartDate = p.StartDate.ToString("dd-MM-yyyy"),
                    p.PolicyTerm,
                    ReminderDate = p.ReminderDate.ToString("dd-MM-yyyy"),
                    EndDate = p.EndDate.ToString("dd-MM-yyyy"),
                    p.PremiumAmount,
                    p.VehicleType
                })
                .ToList<object>();
        }

        private List<object> GetTodayPolicies(int clientId)
        {
            DateTime today = GetISTDateTime().Date;

            return _context.Insurances
                .Where(p => p.ClientId == clientId && p.CreatedDate.Date == today)
                .Select(p => new
                {
                    p.InsuranceId,
                    p.VehicleNo,
                    p.OwnerName,
                    p.MobileNo,
                    p.InsuranceCompany,
                    StartDate = p.StartDate.ToString("dd-MM-yyyy"),
                    p.PolicyTerm,
                    EndDate = p.EndDate.ToString("dd-MM-yyyy"),
                    p.PremiumAmount
                })
                .ToList<object>();
        }

        private object GetPolicyByVehicleNumber(int clientId, string vehicleNo)
        {
            vehicleNo = vehicleNo.ToUpper().Trim();

            return _context.Insurances
                .Where(p => p.ClientId == clientId && p.VehicleNo.ToUpper() == vehicleNo)
                .Select(p => new
                {
                    p.InsuranceId,
                    p.OwnerName,
                    p.MobileNo,
                    p.InsuranceCompany,
                    p.PolicyNumber,
                    p.PremiumAmount,
                    p.VehicleType
                })
                .FirstOrDefault();
        }

        private object GetPolicyById(int clientId, int id)
        {
            return _context.Insurances
                .Where(p => p.ClientId == clientId && p.InsuranceId == id)
                .Select(p => new
                {
                    p.InsuranceId,
                    p.VehicleNo,
                    p.OwnerName,
                    p.MobileNo,
                    p.InsuranceCompany,
                    p.PolicyNumber,
                    StartDate = p.StartDate.ToString("dd-MM-yyyy"),
                    p.PolicyTerm,
                    ReminderDate = p.ReminderDate.ToString("dd-MM-yyyy"),
                    EndDate = p.EndDate.ToString("dd-MM-yyyy"),
                    p.PremiumAmount,
                    p.VehicleType
                })
                .FirstOrDefault();
        }

        private void AddNewPolicy(int clientId, string vehicleNo, string ownerName, string mobileNo,
            string insuranceCompany, string policyNumber, DateTime startDate, int policyTerm,
            DateTime reminderDate, DateTime endDate, decimal premiumAmount, string vehicleType,
            string username, string branch)
        {
            var policy = new Insurance
            {
                ClientId = clientId,
                VehicleNo = vehicleNo.ToUpper(),
                OwnerName = ownerName,
                MobileNo = mobileNo,
                InsuranceCompany = insuranceCompany,
                PolicyNumber = policyNumber,
                StartDate = startDate,
                PolicyTerm = policyTerm,
                ReminderDate = reminderDate,
                EndDate = endDate,
                PremiumAmount = premiumAmount,
                VehicleType = vehicleType,
                UserName = username,
                Branch = branch,
                CreatedDate = GetISTDateTime()  
            };
            _context.Insurances.Add(policy);
            _context.SaveChanges();
        }

        private void RenewPolicy(int clientId, string vehicleNo, string ownerName, string mobileNo,
            string insuranceCompany, string policyNumber, DateTime startDate, int policyTerm,
            DateTime reminderDate, DateTime endDate, decimal premiumAmount, string vehicleType, string username)
        {
            vehicleNo = vehicleNo.ToUpper();

            var policy = _context.Insurances
                .FirstOrDefault(p => p.ClientId == clientId && p.VehicleNo == vehicleNo);

            if (policy != null)
            {
                policy.OwnerName = ownerName;
                policy.MobileNo = mobileNo;
                policy.InsuranceCompany = insuranceCompany;
                policy.PolicyNumber = policyNumber;
                policy.StartDate = startDate;
                policy.PolicyTerm = policyTerm;
                policy.ReminderDate = reminderDate;
                policy.EndDate = endDate;
                policy.PremiumAmount = premiumAmount;
                policy.VehicleType = vehicleType;
            }

            _context.SaveChanges();
        }

        private void UpdatePolicy(int clientId, int id, string vehicleNo, string ownerName, string mobileNo,
            string insuranceCompany, string policyNumber, DateTime startDate, int policyTerm,
            DateTime reminderDate, DateTime endDate, decimal premiumAmount, string vehicleType, string username)
        {
            var policy = _context.Insurances
                .FirstOrDefault(p => p.ClientId == clientId && p.InsuranceId == id);

            if (policy != null)
            {
                policy.VehicleNo = vehicleNo.ToUpper();
                policy.OwnerName = ownerName;
                policy.MobileNo = mobileNo;
                policy.InsuranceCompany = insuranceCompany;
                policy.PolicyNumber = policyNumber;
                policy.StartDate = startDate;
                policy.PolicyTerm = policyTerm;
                policy.ReminderDate = reminderDate;
                policy.EndDate = endDate;
                policy.PremiumAmount = premiumAmount;
                policy.VehicleType = vehicleType;
            }

            _context.SaveChanges();
        }

        private void DeletePolicy(int clientId, int id)
        {
            var policy = _context.Insurances
                .FirstOrDefault(p => p.ClientId == clientId && p.InsuranceId == id);
            if (policy != null)
            {
                _context.Insurances.Remove(policy);
                _context.SaveChanges();
            }
        }
    }
}
