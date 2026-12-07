namespace Helper
{
    public class PagingParameters
    {
        public int PageNumber { get; set; } = 1;
        public int PageSize { get; set; } = 10;
        public string? SortBy { get; set; }

        /// <summary>"asc" or "desc".</summary>
        public string? SortType { get; set; }
    }
}
