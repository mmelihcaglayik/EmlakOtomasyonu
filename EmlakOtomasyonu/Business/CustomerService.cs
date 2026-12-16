using System.Net.Mail;
using System.Text.RegularExpressions;
using EmlakOtomasyonu.DataAccess;
using EmlakOtomasyonu.Entities;
using Microsoft.EntityFrameworkCore;

namespace EmlakOtomasyonu.Business
{
    /// <summary>
    /// Müşteri kayıtları için iş kuralları, doğrulama, CRUD ve arama servisi.
    /// </summary>
    public class CustomerService
    {
        private static readonly Regex AllowedPhoneCharsRegex = new(@"^[\d\s\+\-\(\)]+$", RegexOptions.Compiled);

        private readonly Func<EmlakDbContext> _contextFactory;

        public CustomerService()
            : this(() => new EmlakDbContext())
        {
        }

        public CustomerService(Func<EmlakDbContext> contextFactory)
        {
            ArgumentNullException.ThrowIfNull(contextFactory);
            _contextFactory = contextFactory;
        }

        public ServiceResult<List<Customer>> GetAll()
        {
            try
            {
                using var context = _contextFactory();
                var repository = new EfRepository<Customer>(context);
                var customers = repository.Query(c => c.Properties)
                    .OrderBy(c => c.FullName)
                    .ToList();

                return ServiceResult<List<Customer>>.Success(customers);
            }
            catch (Exception ex)
            {
                return ServiceResult<List<Customer>>.Failure($"Müşteriler listelenirken bir hata oluştu: {ex.Message}");
            }
        }

        public ServiceResult<Customer> GetById(int id)
        {
            try
            {
                if (id <= 0)
                {
                    return ServiceResult<Customer>.Failure("Geçersiz müşteri numarası (ID).");
                }

                using var context = _contextFactory();
                var repository = new EfRepository<Customer>(context);
                var customer = repository.GetById(id, c => c.Properties);

                if (customer == null)
                {
                    return ServiceResult<Customer>.Failure("Aranan müşteri bulunamadı.");
                }

                return ServiceResult<Customer>.Success(customer);
            }
            catch (Exception ex)
            {
                return ServiceResult<Customer>.Failure($"Müşteri bilgisi getirilirken bir hata oluştu: {ex.Message}");
            }
        }

        public ServiceResult<List<Customer>> Search(string? searchText = null, CustomerType? customerType = null)
        {
            try
            {
                using var context = _contextFactory();
                var repository = new EfRepository<Customer>(context);
                IEnumerable<Customer> query = repository.Query(c => c.Properties).ToList();

                if (!string.IsNullOrWhiteSpace(searchText))
                {
                    string term = searchText.Trim();
                    query = query.Where(c =>
                        c.FullName.Contains(term, StringComparison.CurrentCultureIgnoreCase) ||
                        c.Phone.Contains(term, StringComparison.CurrentCultureIgnoreCase) ||
                        c.Email.Contains(term, StringComparison.CurrentCultureIgnoreCase) ||
                        c.Notes.Contains(term, StringComparison.CurrentCultureIgnoreCase));
                }

                if (customerType.HasValue)
                {
                    query = query.Where(c => c.CustomerType == customerType.Value);
                }

                var result = query.OrderBy(c => c.FullName).ToList();
                return ServiceResult<List<Customer>>.Success(result);
            }
            catch (Exception ex)
            {
                return ServiceResult<List<Customer>>.Failure($"Müşteriler aranırken bir hata oluştu: {ex.Message}");
            }
        }

        public ServiceResult<Customer> Add(Customer customer)
        {
            try
            {
                string? validationError = ValidateCustomer(customer);
                if (validationError != null)
                {
                    return ServiceResult<Customer>.Failure(validationError);
                }

                NormalizeFields(customer);
                customer.Properties = new List<Property>();

                using var context = _contextFactory();
                var repository = new EfRepository<Customer>(context);
                repository.Add(customer);

                return ServiceResult<Customer>.Success(customer, "Müşteri başarıyla eklendi.");
            }
            catch (DbUpdateException)
            {
                return ServiceResult<Customer>.Failure("Müşteri veritabanına kaydedilemedi. Lütfen girdiğiniz bilgileri kontrol edin.");
            }
            catch (Exception ex)
            {
                return ServiceResult<Customer>.Failure($"Müşteri eklenirken beklenmeyen bir hata oluştu: {ex.Message}");
            }
        }

        public ServiceResult<Customer> Update(Customer customer)
        {
            try
            {
                if (customer == null || customer.Id <= 0)
                {
                    return ServiceResult<Customer>.Failure("Güncellenecek müşteri bilgisi geçersiz.");
                }

                string? validationError = ValidateCustomer(customer);
                if (validationError != null)
                {
                    return ServiceResult<Customer>.Failure(validationError);
                }

                using var context = _contextFactory();
                var repository = new EfRepository<Customer>(context);
                var existing = repository.GetById(customer.Id);

                if (existing == null)
                {
                    return ServiceResult<Customer>.Failure("Güncellenmek istenen müşteri bulunamadı.");
                }

                NormalizeFields(customer);
                customer.CreatedAt = existing.CreatedAt;
                customer.Properties = new List<Property>();

                repository.Update(customer);

                return ServiceResult<Customer>.Success(customer, "Müşteri bilgileri başarıyla güncellendi.");
            }
            catch (DbUpdateException)
            {
                return ServiceResult<Customer>.Failure("Müşteri güncellenirken veritabanı hatası oluştu.");
            }
            catch (Exception ex)
            {
                return ServiceResult<Customer>.Failure($"Müşteri güncellenirken beklenmeyen bir hata oluştu: {ex.Message}");
            }
        }

        public ServiceResult Delete(int id)
        {
            try
            {
                if (id <= 0)
                {
                    return ServiceResult.Failure("Geçersiz müşteri numarası (ID).");
                }

                using var context = _contextFactory();
                var repository = new EfRepository<Customer>(context);
                var existing = repository.GetById(id);

                if (existing == null)
                {
                    return ServiceResult.Failure("Silinmek istenen müşteri bulunamadı.");
                }

                if (context.Properties.Any(p => p.OwnerId == id))
                {
                    return ServiceResult.Failure("Bu müşteriye ait kayıtlı gayrimenkul ilanı bulunduğu için silinemez.");
                }

                if (context.Appointments.Any(a => a.CustomerId == id))
                {
                    return ServiceResult.Failure("Bu müşteriye ait randevu kayıtları bulunduğu için silinemez.");
                }

                repository.Delete(id);
                return ServiceResult.Success("Müşteri kaydı başarıyla silindi.");
            }
            catch (KeyNotFoundException ex)
            {
                return ServiceResult.Failure(ex.Message);
            }
            catch (DbUpdateException)
            {
                return ServiceResult.Failure("Bu müşteriye bağlı ilan veya randevu bulunduğu için silme işlemi gerçekleştirilemedi.");
            }
            catch (Exception ex)
            {
                return ServiceResult.Failure($"Müşteri silinirken beklenmeyen bir hata oluştu: {ex.Message}");
            }
        }

        private static string? ValidateCustomer(Customer? customer)
        {
            if (customer == null)
            {
                return "Müşteri bilgisi boş olamaz.";
            }

            if (string.IsNullOrWhiteSpace(customer.FullName))
            {
                return "Ad soyad alanı boş bırakılamaz.";
            }

            if (customer.FullName.Trim().Length < 2)
            {
                return "Ad soyad en az 2 karakter olmalıdır.";
            }

            if (string.IsNullOrWhiteSpace(customer.Phone))
            {
                return "Telefon numarası boş bırakılamaz.";
            }

            string phoneTrimmed = customer.Phone.Trim();
            int digitCount = phoneTrimmed.Count(char.IsDigit);
            if (!AllowedPhoneCharsRegex.IsMatch(phoneTrimmed) || digitCount < 10 || digitCount > 15)
            {
                return "Geçerli bir telefon numarası giriniz (ör. 0532 123 45 67).";
            }

            if (!string.IsNullOrWhiteSpace(customer.Email))
            {
                if (!IsValidEmail(customer.Email.Trim()))
                {
                    return "Geçerli bir e-posta adresi giriniz.";
                }
            }

            if (!Enum.IsDefined(customer.CustomerType))
            {
                return "Geçerli bir müşteri türü (Alıcı/Satıcı/Kiracı) seçilmelidir.";
            }

            return null;
        }

        private static bool IsValidEmail(string email)
        {
            try
            {
                var address = new MailAddress(email);
                return address.Address.Equals(email, StringComparison.OrdinalIgnoreCase) && email.Contains('.');
            }
            catch
            {
                return false;
            }
        }

        private static void NormalizeFields(Customer customer)
        {
            customer.FullName = customer.FullName.Trim();
            customer.Phone = customer.Phone.Trim();
            customer.Email = customer.Email?.Trim() ?? string.Empty;
            customer.Notes = customer.Notes?.Trim() ?? string.Empty;
        }
    }
}
