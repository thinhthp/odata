namespace OData.Models
{
    public class CaseRecord
    {
        public int CaseRecordId { get; set; }
        public DateTime Date { get; set; }
        public int CountryId { get; set; }
        public Country Country { get; set; }
        public int? ProvinceId { get; set; }
        public Province Province { get; set; }
        public int Confirmed { get; set; }
        public int Deaths { get; set; }
        public int Recovered { get; set; }
        public int Active { get; set; }
    }
}
