public class EnquirySourceStatsItem
{
    public string EnquirySource { get; set; } = string.Empty;
    public int NumberOfEnquiries { get; set; }
}

public class EnquirySourceStatsResponse
{
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public List<EnquirySourceStatsItem> Data { get; set; } = new();
    public int TotalEnquiries => Data.Sum(x => x.NumberOfEnquiries);
}