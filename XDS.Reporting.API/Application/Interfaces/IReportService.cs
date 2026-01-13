// DTOs/Responses/IReportService.cs
using Microsoft.AspNetCore.Mvc;
using XDS.Reporting.API.Application.DTOs;
using XDS.Reporting.API.Application.DTOs.Requests;
using XDS.Reporting.API.Application.DTOs.Responses;
using XDS.Reporting.API.Application.Models;

namespace XDS.Reporting.API.Application.Interfaces
{
    public interface IReportService
    {
        // Login Reports
        //Task<AppUser?> LoginAsync(string email, string password);
        Task<AppUser?> LoginAsync(string email, string password, string? ipAddress = null, string? userAgent = null);

        //
        Task<List<UserLoginLog>> GetLoginLogsAsync(
            DateTime? from = null,
            DateTime? to = null,
            int? userId = null,
            string? email = null);
        Task LogLoginAttemptAsync(
            int? userId,
            string email,
            string? role,
            string? ipAddress,
            string? userAgent,
            bool success,
            string? failureReason);

        Task LogUserLogoutAsync(int userId);
        //
       
        // Create User
        Task<int> CreateUserAsync(CreateUserRequest request);

        //Get all users
        Task<List<AppUser>> GetAllUsersAsync();

        //Update User
        Task UpdateUserAsync(int id, CreateUserRequest request);

        // Delete User
        Task DeleteUserAsync(int id);

        Task<EnquiryDetailResponse> GetEnquiryDetailAdvancedAsync(AdvancedReportRequest r);
   
        Task<UsageReportResponse> GetUsageReportAsync(
            DateTime startDate,
            DateTime endDate,
            string? subscriberName = null,
            string? productDesc = null,
            List<string>? enquirySources = null,     // ← NOUVEAU : List<string>
            string reportType = "summary",
            int page = 1,
            int pageSize = 100);
        Task<EnquirySourceStatsResponse> GetEnquirySourceStatsByDateRangeAsync( DateTime startDate, DateTime endDate,
            List<string>? selectedSources = null);
        Task<EnquiryDetailResponse> GetEnquiryDetailBySourceAsync(AdvancedReportRequest r);
        // Billing Summary
        // AJOUTE CES 3 LIGNES ICI – C’EST TOUT !
        Task<List<BillingConfigItem>> GetAllBillingConfigsAsync();
        Task UpdateBillingConfigAsync(UpdateBillingConfigRequest request);
        Task<List<BillingSummaryItem>> GetBillingSummaryAsync(DateTime startDate, DateTime endDate, string? productDesc =null);

        // Subscriber List
        Task<List<SubscriberList>> GetSubscriberListAsync();

        Task<EnquiryReportResponse> GetSubscriberEnquiryReportAsync(
        DateTime startDate,
        DateTime endDate,
        string subscriberName,
        string sourceFilter,
        bool isDetailed,
        int page,
        int pageSize
    );

    }
}
