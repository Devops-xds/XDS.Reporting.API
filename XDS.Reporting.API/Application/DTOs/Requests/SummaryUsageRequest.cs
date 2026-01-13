namespace XDS.Reporting.API.Application.DTOs.Requests
{
    public class SummaryUsageRequest
    {
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public string? SubscriberName { get; set; }
    }
}
