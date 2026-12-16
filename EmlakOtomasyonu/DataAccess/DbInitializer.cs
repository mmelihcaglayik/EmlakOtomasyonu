using EmlakOtomasyonu.Entities;

namespace EmlakOtomasyonu.DataAccess
{
    /// <summary>
    /// Uygulama başlangıcında SQLite veritabanını oluşturan ve örnek verileri (Seed Data) yükleyen sınıf.
    /// </summary>
    public static class DbInitializer
    {
        public static void Initialize()
        {
            using var context = new EmlakDbContext();
            Initialize(context);
        }

        public static void Initialize(EmlakDbContext context)
        {
            ArgumentNullException.ThrowIfNull(context);

            context.Database.EnsureCreated();

            if (!context.Customers.Any())
            {
                SeedCustomers(context);
            }

            if (!context.Properties.Any())
            {
                SeedProperties(context);
            }

            if (!context.Appointments.Any())
            {
                SeedAppointments(context);
            }
        }

        private static void SeedCustomers(EmlakDbContext context)
        {
            var customers = new List<Customer>
            {
                new Customer
                {
                    FullName = "Ahmet Yılmaz",
                    Phone = "0532 415 22 10",
                    Email = "ahmet.yilmaz@example.com",
                    CustomerType = CustomerType.Satici,
                    Notes = "Kadıköy ve Ataşehir bölgesinde birden fazla gayrimenkul sahibi.",
                    CreatedAt = DateTime.Now.AddDays(-45)
                },
                new Customer
                {
                    FullName = "Fatma Şahin",
                    Phone = "0533 628 45 90",
                    Email = "fatma.sahin@example.com",
                    CustomerType = CustomerType.Satici,
                    Notes = "İzmir ve Antalya portföy yatırımcısı, hafta içi 10:00-17:00 ulaşılabilir.",
                    CreatedAt = DateTime.Now.AddDays(-38)
                },
                new Customer
                {
                    FullName = "Mehmet Demir",
                    Phone = "0542 719 33 44",
                    Email = "mehmet.demir@example.com",
                    CustomerType = CustomerType.Satici,
                    Notes = "Ankara Çankaya'da ticari mülk ve arsa sahibi.",
                    CreatedAt = DateTime.Now.AddDays(-30)
                },
                new Customer
                {
                    FullName = "Ayşe Kaya",
                    Phone = "0535 812 67 11",
                    Email = "ayse.kaya@example.com",
                    CustomerType = CustomerType.Alici,
                    Notes = "3+1 geniş balkonlu, metroya yakın satılık daire arıyor. Bütçe 8M TL'ye kadar.",
                    CreatedAt = DateTime.Now.AddDays(-20)
                },
                new Customer
                {
                    FullName = "Emre Çelik",
                    Phone = "0505 934 18 25",
                    Email = "emre.celik@example.com",
                    CustomerType = CustomerType.Kiraci,
                    Notes = "Merkezi konumda, otoparklı 2+1 veya 3+1 kiralık daire arıyor.",
                    CreatedAt = DateTime.Now.AddDays(-12)
                },
                new Customer
                {
                    FullName = "Zeynep Arslan",
                    Phone = "0554 321 76 89",
                    Email = "zeynep.arslan@example.com",
                    CustomerType = CustomerType.Alici,
                    Notes = "Yatırımlık müstakil villa veya imarlı arsa ile ilgileniyor.",
                    CreatedAt = DateTime.Now.AddDays(-7)
                }
            };

            context.Customers.AddRange(customers);
            context.SaveChanges();
        }

        private static void SeedProperties(EmlakDbContext context)
        {
            var sellers = context.Customers
                .Where(c => c.CustomerType == CustomerType.Satici)
                .OrderBy(c => c.Id)
                .ToList();

            int? seller1Id = sellers.ElementAtOrDefault(0)?.Id;
            int? seller2Id = sellers.ElementAtOrDefault(1)?.Id ?? seller1Id;
            int? seller3Id = sellers.ElementAtOrDefault(2)?.Id ?? seller1Id;

            var properties = new List<Property>
            {
                new Property
                {
                    Title = "Kadıköy Moda'da Deniz Manzaralı 3+1 Daire",
                    PropertyType = PropertyType.Daire,
                    ListingType = ListingType.Satilik,
                    Price = 7_850_000m,
                    AreaSqm = 135,
                    RoomCount = "3+1",
                    City = "İstanbul",
                    District = "Kadıköy",
                    Address = "Caferağa Mah. Moda Cad. No:48",
                    Description = "Asansörlü, kapalı otoparklı, yenilenmiş mutfak ve geniş balkonlu güney cephe daire.",
                    Status = PropertyStatus.Aktif,
                    OwnerId = seller1Id,
                    CreatedAt = DateTime.Now.AddDays(-28)
                },
                new Property
                {
                    Title = "Ataşehir Finans Merkezi Yanı 2+1 Kiralık Rezidans",
                    PropertyType = PropertyType.Daire,
                    ListingType = ListingType.Kiralik,
                    Price = 42_000m,
                    AreaSqm = 98,
                    RoomCount = "2+1",
                    City = "İstanbul",
                    District = "Ataşehir",
                    Address = "Barbaros Mah. Begonya Sok. No:12",
                    Description = "7/24 güvenlik, spor salonu, yüzme havuzu ve ankastre mutfaklı modern rezidans dairesi.",
                    Status = PropertyStatus.Aktif,
                    OwnerId = seller1Id,
                    CreatedAt = DateTime.Now.AddDays(-24)
                },
                new Property
                {
                    Title = "Urla İskele'de Özel Havuzlu Müstakil 4+1 Villa",
                    PropertyType = PropertyType.Villa,
                    ListingType = ListingType.Satilik,
                    Price = 18_500_000m,
                    AreaSqm = 260,
                    RoomCount = "4+1",
                    City = "İzmir",
                    District = "Urla",
                    Address = "İskele Mah. 2140 Sok. No:6",
                    Description = "500 m² arsa içinde müstakil havuzlu, yerden ısıtmalı ve akıllı ev sistemli lüks villa.",
                    Status = PropertyStatus.Aktif,
                    OwnerId = seller2Id,
                    CreatedAt = DateTime.Now.AddDays(-21)
                },
                new Property
                {
                    Title = "Çankaya Tunalı Hilmi'de Cadde Üzeri Kiralık İşyeri",
                    PropertyType = PropertyType.Isyeri,
                    ListingType = ListingType.Kiralik,
                    Price = 65_000m,
                    AreaSqm = 165,
                    RoomCount = "4 Bölüm",
                    City = "Ankara",
                    District = "Çankaya",
                    Address = "Kavaklıdere Mah. Tunalı Hilmi Cad. No:92",
                    Description = "Yüksek yaya trafiğine sahip, geniş vitrinli, kurumsal firma ve ofis kullanımına uygun dükkan.",
                    Status = PropertyStatus.Aktif,
                    OwnerId = seller3Id,
                    CreatedAt = DateTime.Now.AddDays(-18)
                },
                new Property
                {
                    Title = "Konyaaltı Sahile 300m Mesafede 2+1 Yazlık Daire",
                    PropertyType = PropertyType.Daire,
                    ListingType = ListingType.Kiralik,
                    Price = 34_000m,
                    AreaSqm = 92,
                    RoomCount = "2+1",
                    City = "Antalya",
                    District = "Konyaaltı",
                    Address = "Liman Mah. 15. Sok. No:19",
                    Description = "Site içinde havuzlu, eşyalı ve kliması hazır, sahile yürüme mesafesinde daire.",
                    Status = PropertyStatus.Kiralandi,
                    OwnerId = seller2Id,
                    CreatedAt = DateTime.Now.AddDays(-15)
                },
                new Property
                {
                    Title = "Gölbaşı İncek'te Konut İmarlı Köşe Parsel Arsa",
                    PropertyType = PropertyType.Arsa,
                    ListingType = ListingType.Satilik,
                    Price = 6_400_000m,
                    AreaSqm = 620,
                    RoomCount = "İmarlı",
                    City = "Ankara",
                    District = "Gölbaşı",
                    Address = "İncek Mah. Şehit Savcı Mehmet Selim Kiraz Blv.",
                    Description = "Altyapısı tamamlanmış, villa imarlı, ana yola cepheli yüksek prim potansiyelli arsa.",
                    Status = PropertyStatus.Aktif,
                    OwnerId = seller3Id,
                    CreatedAt = DateTime.Now.AddDays(-11)
                },
                new Property
                {
                    Title = "Nilüfer Özlüce'de Bahçe Katı 4+1 Dubleks Villa",
                    PropertyType = PropertyType.Villa,
                    ListingType = ListingType.Satilik,
                    Price = 12_900_000m,
                    AreaSqm = 215,
                    RoomCount = "4+1",
                    City = "Bursa",
                    District = "Nilüfer",
                    Address = "Yüzüncüyıl Mah. Uğur Mumcu Blv. No:31",
                    Description = "Geniş kış bahçeli, ebeveyn banyolu, metro istasyonuna 5 dakika mesafede sıfır villa.",
                    Status = PropertyStatus.Satildi,
                    OwnerId = seller1Id,
                    CreatedAt = DateTime.Now.AddDays(-9)
                },
                new Property
                {
                    Title = "Beşiktaş Levent'te Plaza Katı Satılık Ofis",
                    PropertyType = PropertyType.Isyeri,
                    ListingType = ListingType.Satilik,
                    Price = 24_000_000m,
                    AreaSqm = 240,
                    RoomCount = "5 Bölüm",
                    City = "İstanbul",
                    District = "Beşiktaş",
                    Address = "Levent Mah. Büyükdere Cad. No:185",
                    Description = "A+ plaza içinde 3 araçlık tahsisli otoparklı, toplantı odalı, taşınmaya hazır ofis.",
                    Status = PropertyStatus.Aktif,
                    OwnerId = seller3Id,
                    CreatedAt = DateTime.Now.AddDays(-5)
                }
            };

            context.Properties.AddRange(properties);
            context.SaveChanges();
        }

        private static void SeedAppointments(EmlakDbContext context)
        {
            var properties = context.Properties.OrderBy(p => p.Id).ToList();
            var buyersOrTenants = context.Customers
                .Where(c => c.CustomerType != CustomerType.Satici)
                .OrderBy(c => c.Id)
                .ToList();

            if (properties.Count < 4 || buyersOrTenants.Count < 3)
            {
                return;
            }

            var customer1 = buyersOrTenants[0];
            var customer2 = buyersOrTenants[1];
            var customer3 = buyersOrTenants[2];

            var appointments = new List<Appointment>
            {
                new Appointment
                {
                    PropertyId = properties[0].Id,
                    CustomerId = customer1.Id,
                    AppointmentDate = DateTime.Today.AddDays(2).AddHours(14),
                    Notes = "Kadıköy 3+1 daire yerinde gösterim ve tapu bilgilerinin paylaşımı.",
                    Status = AppointmentStatus.Planlandi,
                    CreatedAt = DateTime.Now.AddDays(-2)
                },
                new Appointment
                {
                    PropertyId = properties[1].Id,
                    CustomerId = customer2.Id,
                    AppointmentDate = DateTime.Today.AddDays(3).AddHours(11).AddMinutes(30),
                    Notes = "Ataşehir rezidans daire incelemesi ve kira sözleşmesi şartlarının görüşülmesi.",
                    Status = AppointmentStatus.Planlandi,
                    CreatedAt = DateTime.Now.AddDays(-1)
                },
                new Appointment
                {
                    PropertyId = properties[2].Id,
                    CustomerId = customer3.Id,
                    AppointmentDate = DateTime.Today.AddDays(-3).AddHours(15),
                    Notes = "Urla villa gezildi, müşteri fiyat teklifini hafta sonu ileteceğini belirtti.",
                    Status = AppointmentStatus.Tamamlandi,
                    CreatedAt = DateTime.Now.AddDays(-6)
                },
                new Appointment
                {
                    PropertyId = properties[5].Id,
                    CustomerId = customer3.Id,
                    AppointmentDate = DateTime.Today.AddDays(5).AddHours(10),
                    Notes = "İncek arsa parsel konumu ve imar durumu inceleme toplantısı.",
                    Status = AppointmentStatus.Planlandi,
                    CreatedAt = DateTime.Now.AddDays(-1)
                },
                new Appointment
                {
                    PropertyId = properties[3].Id,
                    CustomerId = customer1.Id,
                    AppointmentDate = DateTime.Today.AddDays(-1).AddHours(16),
                    Notes = "Müşteri şehir dışında olduğu için randevu iptal edildi.",
                    Status = AppointmentStatus.Iptal,
                    CreatedAt = DateTime.Now.AddDays(-4)
                }
            };

            context.Appointments.AddRange(appointments);
            context.SaveChanges();
        }
    }
}
