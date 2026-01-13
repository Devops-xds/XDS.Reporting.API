namespace XDS.Reporting.API.Application.DTOs.Responses
{
    // DTOs/Responses/BillingConfigItem.cs
    public class BillingConfigItem
    {
        public int SubscriberID { get; set; }
        public string SubscriberName { get; set; } = "";
        public string BillingModel { get; set; } = "NotConfigured";
        public string EnquirySource { get; set; } = "";
        public string? ProductDesc { get; set; }
        public decimal? MonthlyFee { get; set; }
        public decimal? AnnualFee { get; set; }
        public int? IncludedEnquiries { get; set; }
        public decimal? PricePerEnquiry { get; set; }
        public decimal? PricePerReport { get; set; }

        public string? UpdatedBy { get; set; }
        public DateTime? UpdatedDate { get; set; }
    }

    // DTOs/Requests/UpdateBillingConfigRequest.cs
    public class UpdateBillingConfigRequest
    {
        public int SubscriberID { get; set; }
        public string BillingModel { get; set; } = "";
        public string? ProductDesc { get; set; }
        public string EnquirySource { get; set; } = "";
        public decimal? MonthlyFee { get; set; }
        public decimal? AnnualFee { get; set; }
        public int? IncludedEnquiries { get; set; }
        public decimal? PricePerEnquiry { get; set; }
        public decimal? PricePerReport { get; set; }
        public string UpdatedBy { get; set; } = "Admin";
     
    }
}
