// DTOs/Responses/BillingSummaryItem.cs
namespace XDS.Reporting.API.Application.DTOs.Responses
{
    public class BillingSummaryItem
    {
        public int SubscriberID { get; set; }
        public string SubscriberName { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public string BillingModel { get; set; } = string.Empty;
        public string? ProductDesc { get; set; }
        public string EnquirySource { get; set; } = string.Empty;
        public int EnquiriesThisPeriod { get; set; }
        public decimal AmountToBillGHS { get; set; }
        public decimal? MonthlyFee { get; set; }
        public decimal? AnnualFee { get; set; }
        public int? IncludedEnquiries { get; set; }
        public decimal? PricePerEnquiry { get; set; }
        public decimal? PricePerReport { get; set; }
        public string BillingDetails { get; set; } = ""; // ← NOUVEAU : explication claire pour le PDF
    }
}
