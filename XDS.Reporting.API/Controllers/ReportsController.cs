using Azure;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using XDS.Reporting.API.Application.DTOs.Requests;
using XDS.Reporting.API.Application.DTOs.Responses;
using XDS.Reporting.API.Application.Interfaces;
using static System.Runtime.InteropServices.JavaScript.JSType;


namespace XDS.Reporting.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ReportsController : BaseApiController
    {
        private readonly IReportService _reportService;
        public ReportsController(IReportService reportService) => _reportService = reportService;

       
        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginRequest request)
        {
            var ip = HttpContext.Connection.RemoteIpAddress?.MapToIPv4().ToString() ?? "Inconnu";
            var userAgent = Request.Headers["User-Agent"].ToString();

            var user = await _reportService.LoginAsync(request.Email, request.Password, ip, userAgent);

            if (user == null)
                return Unauthorized(new { message = "Email or passeword incorrect" });

            // Session
            HttpContext.Session.SetString("UserId", user.Id.ToString());
            HttpContext.Session.SetString("Email", user.Email);
            HttpContext.Session.SetString("Role", user.Role);

            return Ok(new
            {
                message = "Connexion successfully",
                user.Role
            });
        }

        [HttpPost("logout")]
        public async Task<IActionResult> Logout()
        {
            var userIdStr = HttpContext.Session.GetString("UserId");

            HttpContext.Session.Clear(); // déconnexion immédiate

            if (int.TryParse(userIdStr, out int userId))
            {
                await _reportService.LogUserLogoutAsync(userId); // ← tout le SQL est ici
            }

            return Ok(new { message = "disconnection successfully" });
        }

        [HttpGet("me")]
        public IActionResult GetCurrentUser()
        {
            if (!IsAuthenticated) return Unauthorized();
            return Ok(new
            {
                Email = HttpContext.Session.GetString("Email"),
                Role = HttpContext.Session.GetString("Role")
            });
        }
        // Admin login logs
        [HttpGet("admin/login-logs")]
        public async Task<IActionResult> GetLoginLogs(
    [FromQuery] DateTime? from = null,
    [FromQuery] DateTime? to = null,
    [FromQuery] int? userId = null,
    [FromQuery] string? email = null)
        {
            var auth = RequireAuth(adminOnly: true);
            if (auth != null) return auth;

            var logs = await _reportService.GetLoginLogsAsync(from, to, userId, email);
            return Ok(logs);
        }

        // ADMIN SEULEMENT : créer un utilisateur
        [HttpPost("admin/users/create")]
        public async Task<IActionResult> AdminCreateUser([FromBody] CreateUserRequest request)
        {
            var auth = RequireAuth(adminOnly: true);
            if (auth != null) return auth;

            try
            {
                await _reportService.CreateUserAsync(request);
                return Ok(new { message = "User created successfully" });
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        /// ADMIN SEULEMENT : lister tous les utilisateurs
        [HttpGet("admin/users")]
        public async Task<IActionResult> AdminGetAllUsers()
        {
            var auth = RequireAuth(adminOnly: true);
            if (auth != null) return auth;

            var users = await _reportService.GetAllUsersAsync();
            return Ok(users);
        }

        // ADMIN SEULEMENT : modifier
        [HttpPut("admin/users/{id}")]
        public async Task<IActionResult> AdminUpdateUser(int id, [FromBody] CreateUserRequest request)
        {
            var auth = RequireAuth(adminOnly: true);
            if (auth != null) return auth;

            await _reportService.UpdateUserAsync(id, request);
            return Ok(new { message = "User Update successfully" });
        }

        // ADMIN SEULEMENT : supprimer
        [HttpDelete("admin/users/{id}")]
        public async Task<IActionResult> AdminDeleteUser(int id)
        {
            var auth = RequireAuth(adminOnly: true);
            if (auth != null) return auth;

            await _reportService.DeleteUserAsync(id);
            return Ok(new { message = "User deleted" });
        }
        //


        //Summary and Detailed
        //    [HttpGet("usage")]
        //    public async Task<IActionResult> GetUsageReport(
        //[FromQuery] string startDate,
        //[FromQuery] string endDate,
        //[FromQuery] string? subscriberName = null,
        //[FromQuery] string? productDesc = null,
        //[FromQuery] string? enquirySource = null,     //  NOUVEAU FILTRE
        //[FromQuery] string reportType = "summary",
        //[FromQuery] int page = 1,
        //[FromQuery] int pageSize = 1000)

        //    {   // Both User and Admin can view
        //        var auth = RequireAuth(adminOnly: false); // User + Admin peuvent voir
        //        if (auth != null) return auth;
        //        //End Both User and Admin can view

        //        if (!DateTime.TryParse(startDate, out var start) ||
        //            !DateTime.TryParse(endDate, out var end))
        //            return BadRequest("Invalid Date Format (YYYY-MM-DD)");

        //        var result = await _reportService.GetUsageReportAsync(
        //            start, end, subscriberName,productDesc, enquirySource ,reportType, page, pageSize);

        //        return Ok(result);
        //    }
        //[HttpGet("usage")]
        //public async Task<IActionResult> GetUsageReport(
        //[FromQuery] string startDate,
        //[FromQuery] string endDate,
        //[FromQuery] string? subscriberName = null,
        //[FromQuery] string? productDesc = null,
        //[FromQuery] List<string>? enquirySources = null,  // ← List pour multi-sélection
        //[FromQuery] string reportType = "summary",
        //[FromQuery] int page = 1,
        //[FromQuery] int pageSize = 1000)
        //{
        //    var auth = RequireAuth(adminOnly: false);
        //    if (auth != null) return auth;

        //    if (!DateTime.TryParse(startDate, out var start) ||
        //        !DateTime.TryParse(endDate, out var end))
        //        return BadRequest("Invalid Date Format (YYYY-MM-DD)");

        //    var result = await _reportService.GetUsageReportAsync(
        //        start, end, subscriberName, productDesc, enquirySources, reportType, page, pageSize);

        //    return Ok(result);
        //}
        [HttpGet("usage")]
        public async Task<IActionResult> GetUsageReport(
    [FromQuery] DateTime startDate,
    [FromQuery] DateTime endDate,
    [FromQuery] string? subscriberName = null,
    [FromQuery] string? productDesc = null,
    [FromQuery] List<string>? enquirySources = null,
    [FromQuery] string reportType = "summary",
    [FromQuery] int page = 1,
    [FromQuery] int pageSize = 100)
        {
            var auth = RequireAuth(adminOnly: false);
            if (auth != null) return auth;

            if (startDate > endDate)
                return BadRequest("startDate must be before endDate");

            page = Math.Max(page, 1);
            pageSize = Math.Clamp(pageSize, 1, 1000);

            var result = await _reportService.GetUsageReportAsync(
                startDate,
                endDate,
                subscriberName,
                productDesc,
                enquirySources,
                reportType,
                page,
                pageSize);

            return Ok(result);
        }


        //Advanced Enquiry Detail
        [HttpGet("enquiry-detail/advanced")]
        public async Task<IActionResult> GetEnquiryDetailAdvanced(
    [FromQuery] string startDate,
    [FromQuery] string endDate,
    [FromQuery] string? subscriberName = null,
    [FromQuery] int? subscriberId = null,
    [FromQuery] int? productId = null,
    [FromQuery] string? productDesc = null,
    [FromQuery] string? subCategoryCode = null,
    [FromQuery] string? systemUser = null,
    [FromQuery] string? systemUserId = null,
    [FromQuery] string? enquiryReason = null,
    [FromQuery] string? searchInput = null,
    [FromQuery] string? searchIdentity = null,
    [FromQuery] List<string>? enquirySource = null,
    [FromQuery] string? enquiryStatus = null,
    [FromQuery] bool excludeTest = true,
    [FromQuery] bool excludeDeleted = true,
    [FromQuery] int page = 1,
    [FromQuery] int pageSize = 100)
        {
            // Both User and Admin can view
            var auth = RequireAuth(adminOnly: false); // User + Admin peuvent voir
            if (auth != null) return auth;
            //End Both User and Admin can view

            if (!DateTime.TryParse(startDate, out var start) || !DateTime.TryParse(endDate, out var end))
                return BadRequest("Invalid Date Format (YYYY-MM-DD)");

            var request = new AdvancedReportRequest
            {
                StartDate = start,
                EndDate = end,
                SubscriberName = subscriberName?.Trim(),
                SubscriberId = subscriberId,
                ProductId = productId,
                ProductDesc = productDesc?.Trim(),
                SubCategoryCode = subCategoryCode?.Trim(),
                SystemUser = systemUser?.Trim(),
                SystemUserId = systemUserId?.Trim(),
                EnquiryReason = enquiryReason?.Trim(),
                SearchInput = searchInput?.Trim(),
                SearchIdentity = searchIdentity?.Trim(),
                EnquirySource = enquirySource,
                EnquiryStatus = enquiryStatus,
                ExcludeTest = excludeTest,
                ExcludeDeleted = excludeDeleted,
                Page = page,
                PageSize = Math.Clamp(pageSize, 1, 1000)
            };

            var result = await _reportService.GetEnquiryDetailAdvancedAsync(request);
            return Ok(result);
        }


        [HttpGet("enquiry-sources/stats-by-date")]
        public async Task<IActionResult> GetEnquirySourceStatsByDate(
    [FromQuery] string startDate,
    [FromQuery] string endDate,
    [FromQuery] List<string>? selectedSources = null)  // ← NOUVEAU PARAMÈTRE
        {
            // Both User and Admin can view
            var auth = RequireAuth(adminOnly: false); // User + Admin peuvent voir
            if (auth != null) return auth;
            //End Both User and Admin can view

            if (!DateTime.TryParse(startDate, out var start) || !DateTime.TryParse(endDate, out var end))
                return BadRequest("Date format invalid. Utilise YYYY-MM-DD");

            if (start > end)
                return BadRequest("Start Date > End Date");

            var result = await _reportService.GetEnquirySourceStatsByDateRangeAsync(
                start.Date,
                end.Date,
                selectedSources);  // ← on passe la sélection

            return Ok(result);
        }

    
        //Billing Report
        [HttpGet("billing-config")]
        public async Task<IActionResult> GetBillingConfig()
      => Ok(await _reportService.GetAllBillingConfigsAsync());

        [HttpPost("billing-config")]
        public async Task<IActionResult> UpdateBillingConfig([FromBody] UpdateBillingConfigRequest request)
        {
            // Admin Only
            var auth = RequireAuth(adminOnly: true); // Admin seulement
            if (auth != null) return auth;
            //End Admin Only

            await _reportService.UpdateBillingConfigAsync(request);
            return Ok(new { message = "Configuration successfully updated" });
        }

     
        [HttpGet("usage-billing")]
        public async Task<IActionResult> GetUsageAndBilling(
     [FromQuery] DateTime startDate,
     [FromQuery] DateTime endDate,
     [FromQuery] string? productDesc )
        {
            // Both User and Admin can view
            var auth = RequireAuth(adminOnly: false); // User + Admin peuvent voir
            if (auth != null) return auth;
            //End Both User and Admin can view

            startDate = startDate.Date;
            endDate = endDate.Date;

            var usageReport = await _reportService.GetUsageReportAsync(
                startDate: startDate,
                endDate: endDate,
                reportType: "summary"); // ← maintenant ça compile !

            var billingSummary = await _reportService.GetBillingSummaryAsync(startDate, endDate, productDesc);
            var configs = await _reportService.GetAllBillingConfigsAsync();

            return Ok(new
            {
                period = $"{startDate:MMMM yyyy}",
                totalEnquiries = usageReport.data.FirstOrDefault(x => x.productDesc == "TOTAL")?.searchCount ?? 0,
                totalRevenueGHS = billingSummary.Sum(x => x.AmountToBillGHS),
                summaryByProduct = usageReport.data,
                billingSummary,
                configs
            });
        }

        // Retrieve SubscriberID and SubscriberName list
        [HttpGet("subscribers")]
        public async Task<IActionResult> GetSubscribers()
        {
            // Both User and Admin can view
            var auth = RequireAuth(adminOnly: false); // User + Admin peuvent voir
            if (auth != null) return auth;
            //End Both User and Admin can view
            var subscribers = await _reportService.GetSubscriberListAsync();
            return Ok(subscribers);
        }
    }
    
    }