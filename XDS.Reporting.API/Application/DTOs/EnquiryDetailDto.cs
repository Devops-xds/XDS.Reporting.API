namespace XDS.Reporting.API.Application.DTOs
{
    public class EnquiryDetailDto
    {
        public DateTime EnquiryDate { get; set; }
        public string SubscriberName { get; set; } = string.Empty;
        public string ProductDesc { get; set; } = string.Empty;
        public string SystemUser { get; set; } = string.Empty;
        public string EnquiryReason { get; set; } = string.Empty;
        public string EnquirySource { get; set; } = string.Empty;
        public string SearchInput { get; set; } = string.Empty;
        public string IDNo { get; set; } = string.Empty;
        public string Surname { get; set; } = string.Empty;
        public string FirstName { get; set; } = string.Empty;
        public string TelephoneNo { get; set; } = string.Empty;
        public string AccountNo { get; set; } = string.Empty;
        public string SubscriberReference { get; set; } = string.Empty;
    }
}
