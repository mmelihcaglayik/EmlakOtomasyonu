namespace EmlakOtomasyonu.Entities
{
    /// <summary>
    /// Tüm varlık sınıflarının türediği soyut temel sınıf (Abstract Base Class).
    /// </summary>
    public abstract class BaseEntity
    {
        public int Id { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public DateTime? UpdatedAt { get; set; }
        public bool IsActive { get; set; } = true;

        /// <summary>
        /// Varlığın özet bilgisini döndürür (Çok biçimlilik / Polymorphism).
        /// </summary>
        public abstract string GetSummary();

        public override string ToString() => GetSummary();
    }
}
