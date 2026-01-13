using XDS.Reporting.API.Shared;

namespace XDS.Reporting.API.Application.DTOs.Responses
{
    public class EnquiryDetailItem
    {
        public string SubscriberID { get; set; } = string.Empty;
        public string EnquiryID { get; set; } = string.Empty;
        public string SubscriberName { get; set; } = string.Empty;
        public string SubCategory { get; set; } = string.Empty;
        public string SubCategoryCode { get; set; } = string.Empty;
        public string SystemUserID { get; set; } = string.Empty;
        public string SystemUser { get; set; } = string.Empty;
        public string EnquiryReason { get; set; } = string.Empty;
        public string EnquiryStatusInd{ get; set; } = string.Empty;
        public DateTime SubscriberEnquiryDate { get; set; }
        public string ProductDesc { get; set; } = string.Empty;
        public string SearchIdentity { get; set; } = string.Empty;
        public string SearchInput { get; set; } = string.Empty;
        public string ProductCategory { get; set; } = string.Empty; // Consumer / Commercial / Mobile
        //public string EnquirySource { get; set; } = string.Empty;
        public string EnquirySource { get; set; } = string.Empty;
        //public List<string>? EnquirySource { get; set; }
        public string EnquiryStatus { get; set; } = string.Empty;
        //public int? TotalRecords { get; set; }
     
    }

    public class EnquiryDetailResponse
    {
       // public List<dynamic>? ProductSummary { get; set; }  // ou crée un DTO ProductCountDto
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public string? SubscriberName { get; set; }
        public string? CompanyPhysicalAddress1 { get; set; }
        public PaginationDto? Pagination { get; set; }
       
        // 2. Dans EnquiryDetailResponse.cs – ajoute ça
        public List<ProductSearchSummary>? ProductSummary { get; set; }
        public List<EnquiryDetailItem> Data { get; set; } = new();
    }
}
