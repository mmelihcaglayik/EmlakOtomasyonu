using EmlakOtomasyonu.DataAccess;
using EmlakOtomasyonu.Entities;
using Microsoft.EntityFrameworkCore;

namespace EmlakOtomasyonu.Business
{
    /// <summary>
    /// Randevu kayıtları için iş kuralları, doğrulama, çakışma kontrolü, CRUD ve arama servisi.
    /// </summary>
    public class AppointmentService
    {
        private readonly Func<EmlakDbContext> _contextFactory;

        public AppointmentService()
            : this(() => new EmlakDbContext())
        {
        }

        public AppointmentService(Func<EmlakDbContext> contextFactory)
        {
            ArgumentNullException.ThrowIfNull(contextFactory);
            _contextFactory = contextFactory;
        }

        public ServiceResult<List<Appointment>> GetAll()
        {
            try
            {
                using var context = _contextFactory();
                var repository = new EfRepository<Appointment>(context);
                var appointments = repository.Query(a => a.Property, a => a.Customer)
                    .OrderByDescending(a => a.AppointmentDate)
                    .ToList();

                return ServiceResult<List<Appointment>>.Success(appointments);
            }
            catch (Exception ex)
            {
                return ServiceResult<List<Appointment>>.Failure($"Randevular listelenirken bir hata oluştu: {ex.Message}");
            }
        }

        public ServiceResult<Appointment> GetById(int id)
        {
            try
            {
                if (id <= 0)
                {
                    return ServiceResult<Appointment>.Failure("Geçersiz randevu numarası (ID).");
                }

                using var context = _contextFactory();
                var repository = new EfRepository<Appointment>(context);
                var appointment = repository.GetById(id, a => a.Property, a => a.Customer);

                if (appointment == null)
                {
                    return ServiceResult<Appointment>.Failure("Aranan randevu bulunamadı.");
                }

                return ServiceResult<Appointment>.Success(appointment);
            }
            catch (Exception ex)
            {
                return ServiceResult<Appointment>.Failure($"Randevu bilgisi getirilirken bir hata oluştu: {ex.Message}");
            }
        }

        public ServiceResult<List<Appointment>> Search(
            string? searchText = null,
            AppointmentStatus? status = null,
            DateTime? startDate = null,
            DateTime? endDate = null)
        {
            try
            {
                if (startDate.HasValue && endDate.HasValue && startDate.Value > endDate.Value)
                {
                    return ServiceResult<List<Appointment>>.Failure("Başlangıç tarihi, bitiş tarihinden sonra olamaz.");
                }

                using var context = _contextFactory();
                var repository = new EfRepository<Appointment>(context);
                IEnumerable<Appointment> query = repository.Query(a => a.Property, a => a.Customer).ToList();

                if (!string.IsNullOrWhiteSpace(searchText))
                {
                    string term = searchText.Trim();
                    query = query.Where(a =>
                        a.Notes.Contains(term, StringComparison.CurrentCultureIgnoreCase) ||
                        (a.Customer != null && a.Customer.FullName.Contains(term, StringComparison.CurrentCultureIgnoreCase)) ||
                        (a.Property != null && a.Property.Title.Contains(term, StringComparison.CurrentCultureIgnoreCase)));
                }

                if (status.HasValue)
                {
                    query = query.Where(a => a.Status == status.Value);
                }

                if (startDate.HasValue)
                {
                    query = query.Where(a => a.AppointmentDate >= startDate.Value);
                }

                if (endDate.HasValue)
                {
                    DateTime endInclusive = endDate.Value.TimeOfDay == TimeSpan.Zero
                        ? endDate.Value.Date.AddDays(1).AddTicks(-1)
                        : endDate.Value;
                    query = query.Where(a => a.AppointmentDate <= endInclusive);
                }

                var result = query.OrderByDescending(a => a.AppointmentDate).ToList();
                return ServiceResult<List<Appointment>>.Success(result);
            }
            catch (Exception ex)
            {
                return ServiceResult<List<Appointment>>.Failure($"Randevular filtrelenirken bir hata oluştu: {ex.Message}");
            }
        }

        public ServiceResult<List<Appointment>> GetUpcoming()
        {
            try
            {
                using var context = _contextFactory();
                var repository = new EfRepository<Appointment>(context);
                DateTime now = DateTime.Now;
                var upcoming = repository.Query(a => a.Property, a => a.Customer)
                    .Where(a => a.Status == AppointmentStatus.Planlandi && a.AppointmentDate >= now)
                    .OrderBy(a => a.AppointmentDate)
                    .ToList();

                return ServiceResult<List<Appointment>>.Success(upcoming);
            }
            catch (Exception ex)
            {
                return ServiceResult<List<Appointment>>.Failure($"Yaklaşan randevular getirilirken hata oluştu: {ex.Message}");
            }
        }

        public ServiceResult<List<Appointment>> GetByCustomerId(int customerId)
        {
            try
            {
                if (customerId <= 0)
                {
                    return ServiceResult<List<Appointment>>.Failure("Geçersiz müşteri numarası (ID).");
                }

                using var context = _contextFactory();
                var repository = new EfRepository<Appointment>(context);
                var appointments = repository.Query(a => a.Property, a => a.Customer)
                    .Where(a => a.CustomerId == customerId)
                    .OrderByDescending(a => a.AppointmentDate)
                    .ToList();

                return ServiceResult<List<Appointment>>.Success(appointments);
            }
            catch (Exception ex)
            {
                return ServiceResult<List<Appointment>>.Failure($"Müşteri randevuları getirilirken hata oluştu: {ex.Message}");
            }
        }

        public ServiceResult<List<Appointment>> GetByPropertyId(int propertyId)
        {
            try
            {
                if (propertyId <= 0)
                {
                    return ServiceResult<List<Appointment>>.Failure("Geçersiz ilan numarası (ID).");
                }

                using var context = _contextFactory();
                var repository = new EfRepository<Appointment>(context);
                var appointments = repository.Query(a => a.Property, a => a.Customer)
                    .Where(a => a.PropertyId == propertyId)
                    .OrderByDescending(a => a.AppointmentDate)
                    .ToList();

                return ServiceResult<List<Appointment>>.Success(appointments);
            }
            catch (Exception ex)
            {
                return ServiceResult<List<Appointment>>.Failure($"İlan randevuları getirilirken hata oluştu: {ex.Message}");
            }
        }

        public ServiceResult<Appointment> Add(Appointment appointment)
        {
            try
            {
                using var context = _contextFactory();
                string? validationError = ValidateAppointment(appointment, context, isNew: true);
                if (validationError != null)
                {
                    return ServiceResult<Appointment>.Failure(validationError);
                }

                appointment.Notes = appointment.Notes?.Trim() ?? string.Empty;
                appointment.Property = null;
                appointment.Customer = null;

                var repository = new EfRepository<Appointment>(context);
                repository.Add(appointment);

                return ServiceResult<Appointment>.Success(appointment, "Randevu başarıyla oluşturuldu.");
            }
            catch (DbUpdateException)
            {
                return ServiceResult<Appointment>.Failure("Randevu veritabanına kaydedilemedi. Seçili müşteri ve ilanı kontrol edin.");
            }
            catch (Exception ex)
            {
                return ServiceResult<Appointment>.Failure($"Randevu oluşturulurken beklenmeyen bir hata oluştu: {ex.Message}");
            }
        }

        public ServiceResult<Appointment> Update(Appointment appointment)
        {
            try
            {
                if (appointment == null || appointment.Id <= 0)
                {
                    return ServiceResult<Appointment>.Failure("Güncellenecek randevu bilgisi geçersiz.");
                }

                using var context = _contextFactory();
                var repository = new EfRepository<Appointment>(context);
                var existing = repository.GetById(appointment.Id);

                if (existing == null)
                {
                    return ServiceResult<Appointment>.Failure("Güncellenmek istenen randevu bulunamadı.");
                }

                string? validationError = ValidateAppointment(appointment, context, isNew: false);
                if (validationError != null)
                {
                    return ServiceResult<Appointment>.Failure(validationError);
                }

                appointment.Notes = appointment.Notes?.Trim() ?? string.Empty;
                appointment.CreatedAt = existing.CreatedAt;
                appointment.Property = null;
                appointment.Customer = null;

                repository.Update(appointment);

                return ServiceResult<Appointment>.Success(appointment, "Randevu başarıyla güncellendi.");
            }
            catch (DbUpdateException)
            {
                return ServiceResult<Appointment>.Failure("Randevu güncellenirken veritabanı hatası oluştu.");
            }
            catch (Exception ex)
            {
                return ServiceResult<Appointment>.Failure($"Randevu güncellenirken beklenmeyen bir hata oluştu: {ex.Message}");
            }
        }

        public ServiceResult Delete(int id)
        {
            try
            {
                if (id <= 0)
                {
                    return ServiceResult.Failure("Geçersiz randevu numarası (ID).");
                }

                using var context = _contextFactory();
                var repository = new EfRepository<Appointment>(context);
                var existing = repository.GetById(id);

                if (existing == null)
                {
                    return ServiceResult.Failure("Silinmek istenen randevu bulunamadı.");
                }

                repository.Delete(id);
                return ServiceResult.Success("Randevu kaydı başarıyla silindi.");
            }
            catch (KeyNotFoundException ex)
            {
                return ServiceResult.Failure(ex.Message);
            }
            catch (DbUpdateException)
            {
                return ServiceResult.Failure("Randevu silinirken veritabanı hatası oluştu.");
            }
            catch (Exception ex)
            {
                return ServiceResult.Failure($"Randevu silinirken beklenmeyen bir hata oluştu: {ex.Message}");
            }
        }

        private static string? ValidateAppointment(Appointment? appointment, EmlakDbContext context, bool isNew)
        {
            if (appointment == null)
            {
                return "Randevu bilgisi boş olamaz.";
            }

            if (appointment.PropertyId <= 0 || !context.Properties.Any(p => p.Id == appointment.PropertyId))
            {
                return "Lütfen geçerli bir gayrimenkul ilanı seçiniz.";
            }

            if (appointment.CustomerId <= 0 || !context.Customers.Any(c => c.Id == appointment.CustomerId))
            {
                return "Lütfen geçerli bir müşteri seçiniz.";
            }

            if (appointment.AppointmentDate == default || appointment.AppointmentDate.Year < 2000)
            {
                return "Lütfen geçerli bir randevu tarihi ve saati giriniz.";
            }

            if (!Enum.IsDefined(appointment.Status))
            {
                return "Geçerli bir randevu durumu seçilmelidir.";
            }

            if (isNew && appointment.Status == AppointmentStatus.Planlandi && appointment.AppointmentDate < DateTime.Now.AddMinutes(-5))
            {
                return "Yeni planlanan randevu geçmiş bir tarih veya saate oluşturulamaz.";
            }

            if (appointment.Status == AppointmentStatus.Planlandi)
            {
                DateTime windowStart = appointment.AppointmentDate.AddMinutes(-30);
                DateTime windowEnd = appointment.AppointmentDate.AddMinutes(30);

                bool hasConflict = context.Appointments.Any(a =>
                    a.Id != appointment.Id &&
                    a.PropertyId == appointment.PropertyId &&
                    a.Status == AppointmentStatus.Planlandi &&
                    a.AppointmentDate >= windowStart &&
                    a.AppointmentDate <= windowEnd);

                if (hasConflict)
                {
                    return "Seçilen gayrimenkul için bu saat aralığında (±30 dk) başka bir planlı randevu bulunmaktadır.";
                }
            }

            return null;
        }
    }
}
