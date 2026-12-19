namespace DAL.Entities
{
    /// <summary>A record searched by name: the Context fills SearchName from both names on every save (Helper.Text.SearchText).</summary>
    public interface ISearchableNames
    {
        string NameAr { get; }
        string NameEn { get; }
        string SearchName { get; set; }
    }
}
