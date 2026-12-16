namespace EmlakOtomasyonu.Entities
{
    /// <summary>
    /// Emlak ofisinin alıcı, satıcı veya kiracı müşterilerini temsil eden varlık sınıfı.
    /// </summary>
    public class Customer : BaseEntity
    {
        public string FullName { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public CustomerType CustomerType { get; set; }
        public string Notes { get; set; } = string.Empty;

        public ICollection<Property> Properties { get; set; } = new List<Property>();

        public override string GetSummary()
        {
            return $"{FullName} ({CustomerType}) - Tel: {Phone}";
        }
    }
}
