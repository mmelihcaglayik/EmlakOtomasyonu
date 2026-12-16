namespace EmlakOtomasyonu.Entities
{
    /// <summary>
    /// Emlak portföyündeki gayrimenkul ilanlarını temsil eden varlık sınıfı.
    /// </summary>
    public class Property : BaseEntity
    {
        private decimal _price;
        private double _areaSqm;

        public string Title { get; set; } = string.Empty;
        public PropertyType PropertyType { get; set; }
        public ListingType ListingType { get; set; }

        /// <summary>
        /// Gayrimenkul fiyatı. Negatif değer kabul etmez (Kapsülleme / Encapsulation).
        /// </summary>
        public decimal Price
        {
            get => _price;
            set
            {
                if (value < 0)
                {
                    throw new ArgumentOutOfRangeException(nameof(Price), "Fiyat negatif olamaz.");
                }

                _price = value;
            }
        }

        /// <summary>
        /// Gayrimenkul alanı (m²). Pozitif değer olmalıdır (Kapsülleme / Encapsulation).
        /// </summary>
        public double AreaSqm
        {
            get => _areaSqm;
            set
            {
                if (value <= 0)
                {
                    throw new ArgumentOutOfRangeException(nameof(AreaSqm), "Alan (m²) sıfırdan büyük olmalıdır.");
                }

                _areaSqm = value;
            }
        }

        public string RoomCount { get; set; } = string.Empty;
        public string City { get; set; } = string.Empty;
        public string District { get; set; } = string.Empty;
        public string Address { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public PropertyStatus Status { get; set; } = PropertyStatus.Aktif;

        public int? OwnerId { get; set; }
        public Customer? Owner { get; set; }

        public override string GetSummary()
        {
            return $"[{ListingType} - {PropertyType}] {Title} | {City}/{District} | {AreaSqm:N0} m² | {Price:N0} TL ({Status})";
        }
    }
}
