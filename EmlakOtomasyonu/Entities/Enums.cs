namespace EmlakOtomasyonu.Entities
{
    public enum PropertyType
    {
        Daire = 1,
        Villa = 2,
        Arsa = 3,
        Isyeri = 4
    }

    public enum ListingType
    {
        Satilik = 1,
        Kiralik = 2
    }

    public enum PropertyStatus
    {
        Aktif = 1,
        Satildi = 2,
        Kiralandi = 3
    }

    public enum CustomerType
    {
        Alici = 1,
        Satici = 2,
        Kiraci = 3
    }

    public enum AppointmentStatus
    {
        Planlandi = 1,
        Tamamlandi = 2,
        Iptal = 3
    }
}
