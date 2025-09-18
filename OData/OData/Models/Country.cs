namespace OData.Models
{
    public class Country
    {
        public int CountryId { get; set; }
        public string Name { get; set; }
        public string? Iso3 { get; set; } // made nullable
        public ICollection<Province> Provinces { get; set; }
        public ICollection<CaseRecord> Cases { get; set; }
    }
}