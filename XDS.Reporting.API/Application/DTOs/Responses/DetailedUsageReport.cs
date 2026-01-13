// Application/DTOs/Responses/DetailedUsageReport.cs
using XDS.Reporting.API.Shared;

namespace XDS.Reporting.API.Application.DTOs.Responses
{
    public class DetailedUsageItem
    {
        public DateTime enquiryDate { get; set; }
        public string subscriberName { get; set; } = string.Empty;
        public string productDesc { get; set; } = string.Empty;
        public string systemUser { get; set; } = string.Empty;
        public string enquiryReason { get; set; } = string.Empty;
        public string searchInput { get; set; } = string.Empty;
        public string idNo { get; set; } = string.Empty;
        public string surname { get; set; } = string.Empty;
        public string firstName { get; set; } = string.Empty;
        public string telephoneNo { get; set; } = string.Empty;
        public string accountNo { get; set; } = string.Empty;
        public string subscriberReference { get; set; } = string.Empty;
        public int? searchCount { get; set; } // Pour la ligne TOTAL
    }

    public class DetailedUsageReportResponse
    {
        public DateTime startDate { get; set; }
        public DateTime endDate { get; set; }
        public string subscriberName { get; set; } = string.Empty;
        public string companyPhysicalAddress1 { get; set; } = string.Empty;
        public string reportType => "Detailed";
        public PaginationDto? pagination { get; set; }
        public List<DetailedUsageItem> data { get; set; } = new();
    }
}