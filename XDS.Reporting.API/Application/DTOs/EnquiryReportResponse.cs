namespace XDS.Reporting.API.Application.DTOs
{
    public class EnquiryReportResponse
    {
        public string CompanyPhysicalAddress1 { get; set; } = string.Empty;
        public int TotalRecords { get; set; }

        public IEnumerable<EnquiryDetailDto>? Details { get; set; }
        public IEnumerable<EnquiryStatDto>? Stats { get; set; }
    }
}
