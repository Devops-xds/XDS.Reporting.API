// Application/DTOs/Responses/UsageReportResponse.cs
using XDS.Reporting.API.Shared;

namespace XDS.Reporting.API.Application.DTOs.Responses
{
    public class UsageReportItem
    {
        public string? productDesc { get; set; }
        public int? searchCount { get; set; }

        // Champs Detailed
        public DateTime? enquiryDate { get; set; }
        public string? subscriberName { get; set; }
        public string? systemUser { get; set; }
        public string? enquiryReason { get; set; }
        public string? searchInput { get; set; }
        public string? idNo { get; set; }

        // CORRIGÉ : On force "N/A" si vide
        public string? surname { get; set; } = "N/A";
        public string? firstName { get; set; } = "N/A";

        public string? telephoneNo { get; set; }
        public string? accountNo { get; set; }
        public string? subscriberReference { get; set; }
    }

    public class UsageReportResponse
    {
        public DateTime startDate { get; set; }
        public DateTime endDate { get; set; }
        public string subscriberName { get; set; } = "All Subscribers";
        public string companyPhysicalAddress1 { get; set; } = string.Empty;
        public string reportType { get; set; } = string.Empty; // "summary" ou "detailed"
        public PaginationDto? pagination { get; set; }
        public List<UsageReportItem> data { get; set; } = new();
    }
}