namespace XDS.Reporting.API.Shared
{
    public class PaginationDto
    {
        public int Page { get; set; }
        public int PageSize { get; set; }
        public int TotalRecords { get; set; }

        // CORRIGÉ : on fait un getter calculé (pas de setter)
        public int TotalPages =>
            TotalRecords > 0
                ? (int)Math.Ceiling(TotalRecords / (double)PageSize)
                : 0;
    }
}
