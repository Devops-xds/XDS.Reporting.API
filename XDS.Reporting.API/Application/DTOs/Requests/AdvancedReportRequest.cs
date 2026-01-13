namespace XDS.Reporting.API.Application.DTOs.Requests
{
    public class AdvancedReportRequest
    {
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }

        // Abonné
        public string? SubscriberName { get; set; }
        public int? SubscriberId { get; set; }

        // Produit
        public int? ProductId { get; set; }
        public string? ProductDesc { get; set; }
        // Category (via Subscriber.CategoryCode)
        public string? CategoryCode { get; set; }

        // SubCategory (via Subscriber.SubCategoryCode)
        public string? SubCategoryCode { get; set; }

        // Utilisateur système
        public string? SystemUser { get; set; }
        public string? SystemUserId { get; set; }

        // Raison & recherche
        public string? EnquiryReason { get; set; }
        public string? SearchInput { get; set; }
        public string? SearchIdentity { get; set; }

        // Source & statut
        // ANCIEN – garde pour compatibilité
        //public string? EnquirySource { get; set; }
        // I add EnquirySource as List 

        // NOUVEAU – FILTRE MULTIPLE
        public List<string>? EnquirySource { get; set; }
        public string? EnquiryStatus { get; set; } // "Complete" ou "Pending"
        public string? EnquiryType { get; set; } // "Manual" ou "Automatic"
        public string? EnquiryStatusInd { get; set; } // C ou P

        // Options
        public bool ExcludeTest { get; set; } = true;
        public bool ExcludeDeleted { get; set; } = true;

        // Pagination
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 100;
    }
}