using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PUC.Filters;
using PUC.Helpers;
using PUC_all.Helper;
using PUC_all.Models;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;

namespace PUC.Controllers
{
    public class VehicleController : Controller
    {
        private readonly ApplicationDbContext _context;

        public VehicleController(ApplicationDbContext context)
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
        public IActionResult Index(string vehicleNo = null, string mobileNo = null,
            string startDate = null, string endDate = null, string reminderDate = null, bool loadAll = false)
        {
            var userData = UserCookieHelper.GetUserDataFromCookie(Request);
            if (userData == null)
                return RedirectToAction("Login", "Home");

            ViewBag.Username = userData.UserName;
            ViewBag.Name = userData.Name;
            ViewBag.Branch = userData.Branch;

            ViewBag.VehicleNo = vehicleNo;
            ViewBag.MobileNo = mobileNo;
            ViewBag.StartDate = startDate;
            ViewBag.EndDate = endDate;
            ViewBag.ReminderDate = reminderDate;
            ViewBag.LoadAll = loadAll;

            List<object> vehicles;

            if (loadAll)
            {
                vehicles = GetAllVehicles(userData.UserId);
                ViewBag.TotalCount = vehicles.Count;
                TempData["InfoMessage"] = $"Loaded all {vehicles.Count} vehicles. This may take time to display.";
            }
            else if (!string.IsNullOrEmpty(vehicleNo) || !string.IsNullOrEmpty(mobileNo) ||
                     !string.IsNullOrEmpty(startDate) || !string.IsNullOrEmpty(endDate) || !string.IsNullOrEmpty(reminderDate))
            {
                vehicles = GetFilteredVehicles(userData.UserId, vehicleNo, mobileNo, startDate, endDate, reminderDate);
                ViewBag.TotalCount = vehicles.Count;
            }
            else
            {
                vehicles = new List<object>();
                ViewBag.ShowFilterPrompt = true;
            }

            return View(vehicles);
        }
        
        private List<object> GetAllVehicles(int clientId)
        {
            //string tenDaysAgoDate = GetISTDateTime().AddDays(-10).ToString("ddMMyyyy", CultureInfo.InvariantCulture);

            var vehicles = _context.Vehicles
                .Where(v => v.ClientId == clientId &&
                            v.StartDate != null)
                .AsEnumerable()
                .OrderByDescending(v => ParseDateString(v.StartDate))
                .Select(v => new
                {
                    CustomerId = v.VehicleId,
                    VehicleNo = v.VehicleNo ?? "",  // ✅ Handle NULL
                    MobileNo = v.MobileNo ?? "",
                    StartDate = v.StartDate ?? "",
                    Month = v.Month ?? "",
                    ReminderDate = v.ReminderDate ?? "",
                    EndDate = v.EndDate ?? ""
                }).ToList<object>();

            return vehicles;
        }

        private int GetReminderDaysForUser(string username)
        {
            try
            {
                var reminderSetting = _context.ReminderSettings
                    .FirstOrDefault(r => r.UserName == username);

                // Default to 7 days if not found
                return reminderSetting?.ReminderDays ?? 7;
            }
            catch
            {
                // Default to 7 days on error
                return 7;
            }
        }
        private List<object> GetFilteredVehicles(int clientId, string vehicleNo, string mobileNo,
            string startDate, string endDate, string reminderDate)
        {
            var query = _context.Vehicles
                .Where(v => v.ClientId == clientId)
                .AsQueryable();

            if (!string.IsNullOrEmpty(vehicleNo))
            {
                string filter = vehicleNo.Trim().ToUpper();
                query = query.Where(v => v.VehicleNo != null && v.VehicleNo.ToUpper().Contains(filter));
            }

            if (!string.IsNullOrEmpty(mobileNo))
            {
                string filter = mobileNo.Trim();
                query = query.Where(v => v.MobileNo != null && v.MobileNo.Contains(filter));
            }

            if (!string.IsNullOrEmpty(startDate))
            {
                query = query.Where(v => v.StartDate == startDate);
            }

            if (!string.IsNullOrEmpty(endDate))
            {
                query = query.Where(v => v.EndDate == endDate);
            }

            if (!string.IsNullOrEmpty(reminderDate))
            {
                query = query.Where(v => v.ReminderDate == reminderDate);
            }

            return query
                .OrderByDescending(v => v.VehicleId)
                .Take(1000)
                .Select(v => new
                {
                    CustomerId = v.VehicleId,
                    VehicleNo = v.VehicleNo,
                    MobileNo = v.MobileNo,
                    StartDate = v.StartDate,
                    Month = v.Month,
                    ReminderDate = v.ReminderDate,
                    EndDate = v.EndDate
                })
                .ToList<object>();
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
        [HttpGet]
        public IActionResult Create()
        {
            try
            {
                var userData = UserCookieHelper.GetUserDataFromCookie(Request);

                TimeZoneInfo istZone = TimeZoneInfo.FindSystemTimeZoneById("India Standard Time");
                DateTime istNow = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, istZone);

                ViewBag.TodayDate = istNow.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);

                int reminderDays = GetReminderDaysForUser(userData.UserName);
                ViewBag.ReminderDays = reminderDays;

                return View();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"❌ Create GET Error: {ex.Message}");
                ViewBag.ErrorMessage = $"Error loading page: {ex.Message}";
                return View();
            }
        }
        [HttpPost]
        public async Task<IActionResult> Create(string vehicleNo, string mobileNo, string startDate, int month,
     string reminderDate, string endDate, string actionType)
        {
            var userData = UserCookieHelper.GetUserDataFromCookie(Request);
            if (userData == null)
            {
                if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                    return Json(new { success = false, message = "Session expired. Please login again." });

                TempData["ErrorMessage"] = "Session expired. Please login again.";
                return RedirectToAction("Login", "Home");
            }

            try
            {
                if (actionType == "Add")
                {
                    await AddNewVehicleAsync(
                        userData.UserId,
                        vehicleNo,
                        mobileNo,
                        startDate,
                        month.ToString(),
                        reminderDate,
                        endDate,
                        userData.UserName
                    );

                    if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                        return Json(new { success = true, message = "Vehicle registered successfully!" });

                    TempData["SuccessMessage"] = "Vehicle registered successfully!";
                    return RedirectToAction("Create");
                }

                if (actionType == "Renew")
                {
                    await RenewVehicleAsync(
                        userData.UserId,
                        vehicleNo,
                        mobileNo,
                        startDate,
                        month.ToString(),
                        reminderDate,
                        endDate,
                        userData.UserName
                    );

                    if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                        return Json(new { success = true, message = "Vehicle renewed successfully!" });

                    TempData["SuccessMessage"] = "Vehicle renewed successfully!";
                    return RedirectToAction("Create");
                }

                if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                    return Json(new { success = false, message = "Invalid action type." });

                TempData["ErrorMessage"] = "Invalid action type.";
                return RedirectToAction("Create");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Create Error: " + ex.Message);
                string errorMsg = ex.Message;

                if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                    return Json(new { success = false, message = "Error: " + errorMsg });

                TempData["ErrorMessage"] = "Error: " + errorMsg;
                return RedirectToAction("Create");
            }
        }


        [HttpGet]
        public JsonResult GetTodayVehiclesAjax()
        {
            try
            {
                var userData = UserCookieHelper.GetUserDataFromCookie(Request);
                var todayVehicles = GetTodayVehicles(userData.UserId);

                return Json(new { success = true, vehicles = todayVehicles });
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"❌ GetTodayVehiclesAjax Error: {ex.Message}");
                return Json(new { success = false, message = ex.Message });
            }
        }
        private List<VehicleDto> GetTodayVehicles(int clientId)
        {
            try
            {
                DateTime istNow = DateTime.UtcNow.AddHours(5).AddMinutes(30);
                string todayDate = istNow.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);

                var vehicles = _context.Vehicles
                    .AsNoTracking()
                    .Where(v => v.ClientId == clientId && v.StartDate == todayDate)
                    .OrderByDescending(v => v.VehicleId)
                    .Select(v => new VehicleDto
                    {
                        CustomerId = v.VehicleId,
                        VehicleNo = v.VehicleNo,
                        MobileNo = v.MobileNo,
                        StartDate = v.StartDate,
                        Month = v.Month,
                        ReminderDate = v.ReminderDate,
                        EndDate = v.EndDate
                    })
                    .ToList();

                System.Diagnostics.Debug.WriteLine($"✅ Retrieved {vehicles.Count} vehicles, first ID: {vehicles.FirstOrDefault()?.CustomerId}");
                return vehicles;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"❌ GetTodayVehicles Error: {ex.Message}");
                System.Diagnostics.Debug.WriteLine($"Stack: {ex.StackTrace}");
                return new List<VehicleDto>();
            }
        }

        private async Task AddNewVehicleAsync(int clientId, string vehicleNo, string mobileNo,
    string startDate, string month, string reminderDate, string endDate, string username)
        {
            vehicleNo = vehicleNo.ToUpper().Trim();

            var newVehicle = new Vehicle
            {
                ClientId = clientId,
                VehicleNo = vehicleNo,
                MobileNo = mobileNo,
                StartDate = startDate,
                Month = month,
                ReminderDate = reminderDate,
                EndDate = endDate,
                UserName = username
            };

            _context.Vehicles.Add(newVehicle);
            await _context.SaveChangesAsync();
        }


        private async Task RenewVehicleAsync(int clientId, string vehicleNo, string mobileNo, string startDate,
    string month, string reminderDate, string endDate, string username)
        {
            vehicleNo = vehicleNo.ToUpper().Trim();

            var vehicle = await _context.Vehicles.FirstOrDefaultAsync(v =>
                v.VehicleNo == vehicleNo && v.ClientId == clientId);

            if (vehicle == null)
                throw new Exception($"Vehicle {vehicleNo} not found for this client.");

            // Update all fields including UserName and Branch
            vehicle.MobileNo = mobileNo;
            vehicle.StartDate = startDate;
            vehicle.Month = month;
            vehicle.ReminderDate = reminderDate;
            vehicle.EndDate = endDate;
            vehicle.UserName = username;

            await _context.SaveChangesAsync();
        }



        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            try
            {
                var userData = UserCookieHelper.GetUserDataFromCookie(Request);
                int clientId = userData.UserId;

                var vehicle = await _context.Vehicles
                    .Where(v => v.VehicleId == id && v.ClientId == clientId)
                    .Select(v => new
                    {
                        customerId = v.VehicleId,
                        vehicleNo = v.VehicleNo,
                        mobileNo = v.MobileNo,
                        startDate = v.StartDate,
                        month = v.Month,
                        reminderDate = v.ReminderDate,
                        endDate = v.EndDate
                    })
                    .FirstOrDefaultAsync();

                if (vehicle == null)
                    return Json(new { success = false, message = "Vehicle not found" });

                return Json(new { success = true, vehicle = vehicle });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Error: " + ex.Message });
            }
        }

        [HttpPost]
        public async Task<IActionResult> EditVehicle(int CustomerId, string VehicleNo, string MobileNo,
     string StartDate, string Month, string ReminderDate, string EndDate, string returnUrl)
        {
            try
            {
                var userData = UserCookieHelper.GetUserDataFromCookie(Request);

                await UpdateVehicleAsync(userData.UserId, CustomerId, VehicleNo, MobileNo,
                    StartDate, Month, ReminderDate, EndDate);

                return Json(new
                {
                    success = true,
                    message = "Vehicle updated successfully!",
                    redirectUrl = returnUrl ?? Url.Action("Dashboard", "Home")  // Default fallback
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Error updating vehicle: " + ex.Message });
            }
        }


        private async Task UpdateVehicleAsync(int clientId, int vehicleId, string vehicleNo,
            string mobileNo, string startDate, string month, string reminderDate, string endDate)
        {
            vehicleNo = vehicleNo.ToUpper().Trim();

            var vehicle = await _context.Vehicles
                .FirstOrDefaultAsync(v => v.VehicleId == vehicleId && v.ClientId == clientId);

            if (vehicle != null)
            {
                vehicle.VehicleNo = vehicleNo;
                vehicle.MobileNo = mobileNo;
                vehicle.StartDate = startDate;
                vehicle.Month = month;
                vehicle.ReminderDate = reminderDate;
                vehicle.EndDate = endDate;

                await _context.SaveChangesAsync();
            }
            else
            {
                throw new Exception("Vehicle not found or access denied");
            }
        }



        [HttpPost]
        public async Task<IActionResult> CheckVehicle(string vehicleNo)
        {
            try
            {
                var userData = UserCookieHelper.GetUserDataFromCookie(Request);
                if (userData == null)
                    return Json(new { exists = false, message = "User not authenticated" });

                int clientId = userData.UserId;
                vehicleNo = vehicleNo.ToUpper().Trim();

                var vehicle = await _context.Vehicles
                    .Where(v => v.VehicleNo == vehicleNo && v.ClientId == clientId)
                    .Select(v => new
                    {
                        customerId = v.VehicleId,
                        vehicleNo = v.VehicleNo,
                        mobileNo = v.MobileNo,
                        exists = true
                    })
                    .FirstOrDefaultAsync();

                if (vehicle != null)
                {
                    return Json(new
                    {
                        exists = true,
                        customerId = vehicle.customerId,
                        vehicleNo = vehicle.vehicleNo,
                        mobileNo = vehicle.mobileNo
                    });
                }

                return Json(new { exists = false });
            }
            catch (Exception ex)
            {
                return Json(new { exists = false, message = "Error: " + ex.Message });
            }
        }

        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                var userData = UserCookieHelper.GetUserDataFromCookie(Request);

                await DeleteVehicleAsync(userData.UserId, id);

                return Json(new { success = true, message = "Vehicle deleted successfully!" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Error deleting vehicle: " + ex.Message });
            }
        }

        private async Task DeleteVehicleAsync(int clientId, int vehicleId)
        {
            var vehicle = await _context.Vehicles
                .FirstOrDefaultAsync(v => v.VehicleId == vehicleId && v.ClientId == clientId);

            if (vehicle != null)
            {
                _context.Vehicles.Remove(vehicle);
                await _context.SaveChangesAsync();
            }
            else
            {
                throw new Exception("Vehicle not found or access denied");
            }
        }


    }
}