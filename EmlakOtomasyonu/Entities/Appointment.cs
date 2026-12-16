namespace EmlakOtomasyonu.Entities
{
    /// <summary>
    /// Müşteri ve gayrimenkul arasındaki görüşme/gösterim randevularını temsil eden varlık sınıfı.
    /// </summary>
    public class Appointment : BaseEntity
    {
        public int PropertyId { get; set; }
        public Property? Property { get; set; }

        public int CustomerId { get; set; }
        public Customer? Customer { get; set; }

        public DateTime AppointmentDate { get; set; }
        public string Notes { get; set; } = string.Empty;
        public AppointmentStatus Status { get; set; } = AppointmentStatus.Planlandi;

        public override string GetSummary()
        {
            string customerInfo = Customer != null ? Customer.FullName : $"Müşteri #{CustomerId}";
            string propertyInfo = Property != null ? Property.Title : $"İlan #{PropertyId}";
            return $"{AppointmentDate:dd.MM.yyyy HH:mm} | {customerInfo} - {propertyInfo} ({Status})";
        }
    }
}
