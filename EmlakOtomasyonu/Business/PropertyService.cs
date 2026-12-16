using EmlakOtomasyonu.DataAccess;
using EmlakOtomasyonu.Entities;
using Microsoft.EntityFrameworkCore;

namespace EmlakOtomasyonu.Business
{
    /// <summary>
    /// Gayrimenkul ilanları için iş kuralları, doğrulama, CRUD ve arama servisi.
    /// </summary>
    public class PropertyService
    {
        private readonly Func<EmlakDbContext> _contextFactory;

        public PropertyService()
            : this(() => new EmlakDbContext())
        {
        }

        public PropertyService(Func<EmlakDbContext> contextFactory)
        {
            ArgumentNullException.ThrowIfNull(contextFactory);
            _contextFactory = contextFactory;
        }

        public ServiceResult<List<Property>> GetAll()
        {
            try
            {
                using var context = _contextFactory();
                var repository = new EfRepository<Property>(context);
                var properties = repository.Query(p => p.Owner)
                    .OrderByDescending(p => p.CreatedAt)
                    .ToList();

                return ServiceResult<List<Property>>.Success(properties);
            }
            catch (Exception ex)
            {
                return ServiceResult<List<Property>>.Failure($"İlanlar listelenirken bir hata oluştu: {ex.Message}");
            }
        }

        public ServiceResult<Property> GetById(int id)
        {
            try
            {
                if (id <= 0)
                {
                    return ServiceResult<Property>.Failure("Geçersiz ilan numarası (ID).");
                }

                using var context = _contextFactory();
                var repository = new EfRepository<Property>(context);
                var property = repository.GetById(id, p => p.Owner);

                if (property == null)
                {
                    return ServiceResult<Property>.Failure("Aranan gayrimenkul ilanı bulunamadı.");
                }

                return ServiceResult<Property>.Success(property);
            }
            catch (Exception ex)
            {
                return ServiceResult<Property>.Failure($"İlan bilgisi getirilirken bir hata oluştu: {ex.Message}");
            }
        }

        public ServiceResult<List<Property>> Search(
            string? searchText = null,
            PropertyType? propertyType = null,
            ListingType? listingType = null,
            PropertyStatus? status = null,
            string? city = null,
            decimal? minPrice = null,
            decimal? maxPrice = null)
        {
            try
            {
                if (minPrice.HasValue && minPrice.Value < 0)
                {
                    return ServiceResult<List<Property>>.Failure("Minimum fiyat negatif olamaz.");
                }

                if (maxPrice.HasValue && maxPrice.Value < 0)
                {
                    return ServiceResult<List<Property>>.Failure("Maksimum fiyat negatif olamaz.");
                }

                if (minPrice.HasValue && maxPrice.HasValue && minPrice.Value > maxPrice.Value)
                {
                    return ServiceResult<List<Property>>.Failure("Minimum fiyat, maksimum fiyattan büyük olamaz.");
                }

                using var context = _contextFactory();
                var repository = new EfRepository<Property>(context);
                IEnumerable<Property> query = repository.Query(p => p.Owner).ToList();

                if (!string.IsNullOrWhiteSpace(searchText))
                {
                    string term = searchText.Trim();
                    query = query.Where(p =>
                        p.Title.Contains(term, StringComparison.CurrentCultureIgnoreCase) ||
                        p.City.Contains(term, StringComparison.CurrentCultureIgnoreCase) ||
                        p.District.Contains(term, StringComparison.CurrentCultureIgnoreCase) ||
                        p.Address.Contains(term, StringComparison.CurrentCultureIgnoreCase) ||
                        p.Description.Contains(term, StringComparison.CurrentCultureIgnoreCase) ||
                        p.RoomCount.Contains(term, StringComparison.CurrentCultureIgnoreCase) ||
                        (p.Owner != null && p.Owner.FullName.Contains(term, StringComparison.CurrentCultureIgnoreCase)));
                }

                if (propertyType.HasValue)
                {
                    query = query.Where(p => p.PropertyType == propertyType.Value);
                }

                if (listingType.HasValue)
                {
                    query = query.Where(p => p.ListingType == listingType.Value);
                }

                if (status.HasValue)
                {
                    query = query.Where(p => p.Status == status.Value);
                }

                if (!string.IsNullOrWhiteSpace(city))
                {
                    string cityTerm = city.Trim();
                    query = query.Where(p => p.City.Equals(cityTerm, StringComparison.CurrentCultureIgnoreCase));
                }

                if (minPrice.HasValue)
                {
                    query = query.Where(p => p.Price >= minPrice.Value);
                }

                if (maxPrice.HasValue)
                {
                    query = query.Where(p => p.Price <= maxPrice.Value);
                }

                var result = query.OrderByDescending(p => p.CreatedAt).ToList();
                return ServiceResult<List<Property>>.Success(result);
            }
            catch (Exception ex)
            {
                return ServiceResult<List<Property>>.Failure($"İlanlar filtrelenirken bir hata oluştu: {ex.Message}");
            }
        }

        public ServiceResult<List<Property>> GetByOwnerId(int ownerId)
        {
            try
            {
                if (ownerId <= 0)
                {
                    return ServiceResult<List<Property>>.Failure("Geçersiz mülk sahibi numarası (ID).");
                }

                using var context = _contextFactory();
                var repository = new EfRepository<Property>(context);
                var properties = repository.Query(p => p.Owner)
                    .Where(p => p.OwnerId == ownerId)
                    .OrderByDescending(p => p.CreatedAt)
                    .ToList();

                return ServiceResult<List<Property>>.Success(properties);
            }
            catch (Exception ex)
            {
                return ServiceResult<List<Property>>.Failure($"Müşteriye ait ilanlar getirilirken hata oluştu: {ex.Message}");
            }
        }

        public ServiceResult<Property> Add(Property property)
        {
            try
            {
                using var context = _contextFactory();
                string? validationError = ValidateProperty(property, context);
                if (validationError != null)
                {
                    return ServiceResult<Property>.Failure(validationError);
                }

                NormalizeFields(property);
                property.Owner = null;

                var repository = new EfRepository<Property>(context);
                repository.Add(property);

                return ServiceResult<Property>.Success(property, "Gayrimenkul ilanı başarıyla eklendi.");
            }
            catch (ArgumentOutOfRangeException ex)
            {
                return ServiceResult<Property>.Failure(ex.Message);
            }
            catch (DbUpdateException)
            {
                return ServiceResult<Property>.Failure("İlan veritabanına kaydedilemedi. Lütfen girdiğiniz bilgileri ve seçili mülk sahibini kontrol edin.");
            }
            catch (Exception ex)
            {
                return ServiceResult<Property>.Failure($"İlan eklenirken beklenmeyen bir hata oluştu: {ex.Message}");
            }
        }

        public ServiceResult<Property> Update(Property property)
        {
            try
            {
                if (property == null || property.Id <= 0)
                {
                    return ServiceResult<Property>.Failure("Güncellenecek ilan bilgisi geçersiz.");
                }

                using var context = _contextFactory();
                var repository = new EfRepository<Property>(context);
                var existing = repository.GetById(property.Id);

                if (existing == null)
                {
                    return ServiceResult<Property>.Failure("Güncellenmek istenen gayrimenkul ilanı bulunamadı.");
                }

                string? validationError = ValidateProperty(property, context);
                if (validationError != null)
                {
                    return ServiceResult<Property>.Failure(validationError);
                }

                NormalizeFields(property);
                property.CreatedAt = existing.CreatedAt;
                property.Owner = null;

                repository.Update(property);

                return ServiceResult<Property>.Success(property, "Gayrimenkul ilanı başarıyla güncellendi.");
            }
            catch (ArgumentOutOfRangeException ex)
            {
                return ServiceResult<Property>.Failure(ex.Message);
            }
            catch (DbUpdateException)
            {
                return ServiceResult<Property>.Failure("İlan güncellenirken veritabanı hatası oluştu. Seçili mülk sahibini kontrol edin.");
            }
            catch (Exception ex)
            {
                return ServiceResult<Property>.Failure($"İlan güncellenirken beklenmeyen bir hata oluştu: {ex.Message}");
            }
        }

        public ServiceResult Delete(int id)
        {
            try
            {
                if (id <= 0)
                {
                    return ServiceResult.Failure("Geçersiz ilan numarası (ID).");
                }

                using var context = _contextFactory();
                var repository = new EfRepository<Property>(context);
                var existing = repository.GetById(id);

                if (existing == null)
                {
                    return ServiceResult.Failure("Silinmek istenen gayrimenkul ilanı bulunamadı.");
                }

                bool hasAppointments = context.Appointments.Any(a => a.PropertyId == id);
                if (hasAppointments)
                {
                    return ServiceResult.Failure("Bu gayrimenkule bağlı randevu kayıtları bulunduğu için silinemez. Önce ilgili randevuları silin.");
                }

                repository.Delete(id);
                return ServiceResult.Success("Gayrimenkul ilanı başarıyla silindi.");
            }
            catch (KeyNotFoundException ex)
            {
                return ServiceResult.Failure(ex.Message);
            }
            catch (DbUpdateException)
            {
                return ServiceResult.Failure("Bu gayrimenkule bağlı başka kayıtlar bulunduğu için silme işlemi gerçekleştirilemedi.");
            }
            catch (Exception ex)
            {
                return ServiceResult.Failure($"İlan silinirken beklenmeyen bir hata oluştu: {ex.Message}");
            }
        }

        private static string? ValidateProperty(Property? property, EmlakDbContext context)
        {
            if (property == null)
            {
                return "Gayrimenkul bilgisi boş olamaz.";
            }

            if (string.IsNullOrWhiteSpace(property.Title))
            {
                return "İlan başlığı boş bırakılamaz.";
            }

            if (property.Title.Trim().Length < 3)
            {
                return "İlan başlığı en az 3 karakter olmalıdır.";
            }

            if (property.Price <= 0)
            {
                return "Fiyat sıfırdan büyük olmalıdır.";
            }

            if (property.AreaSqm <= 0)
            {
                return "Alan (m²) sıfırdan büyük olmalıdır.";
            }

            if (string.IsNullOrWhiteSpace(property.City))
            {
                return "Şehir alanı boş bırakılamaz.";
            }

            if (string.IsNullOrWhiteSpace(property.District))
            {
                return "İlçe alanı boş bırakılamaz.";
            }

            if (!Enum.IsDefined(property.PropertyType))
            {
                return "Geçerli bir gayrimenkul türü seçilmelidir.";
            }

            if (!Enum.IsDefined(property.ListingType))
            {
                return "Geçerli bir ilan türü (Satılık/Kiralık) seçilmelidir.";
            }

            if (!Enum.IsDefined(property.Status))
            {
                return "Geçerli bir ilan durumu seçilmelidir.";
            }

            if (property.OwnerId.HasValue)
            {
                if (property.OwnerId.Value <= 0 || !context.Customers.Any(c => c.Id == property.OwnerId.Value))
                {
                    return "Seçilen mülk sahibi sistemde bulunamadı.";
                }
            }

            return null;
        }

        private static void NormalizeFields(Property property)
        {
            property.Title = property.Title.Trim();
            property.RoomCount = property.RoomCount?.Trim() ?? string.Empty;
            property.City = property.City.Trim();
            property.District = property.District.Trim();
            property.Address = property.Address?.Trim() ?? string.Empty;
            property.Description = property.Description?.Trim() ?? string.Empty;
        }
    }
}
