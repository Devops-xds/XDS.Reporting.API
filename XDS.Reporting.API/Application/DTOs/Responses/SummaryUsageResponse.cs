namespace XDS.Reporting.API.Application.DTOs.Responses
{
    public class SummaryUsageItem
    {
        public string ProductDesc { get; set; } = string.Empty;
        public int SearchCount { get; set; }
    }
    public class SummaryUsageResponse
    {
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public string? SubscriberName { get; set; }
        public string? CompanyPhysicalAddress1 { get; set; }
        public List<SummaryUsageItem> Data { get; set; } = new();
    }
}
