namespace OData.Models
{
    public class Province
    {
        public int ProvinceId { get; set; }
        public string Name { get; set; }
        public double Lat { get; set; }
        public double Long { get; set; }
        public int CountryId { get; set; }
        public Country Country { get; set; }
        public ICollection<CaseRecord> Cases { get; set; }
    }
}
