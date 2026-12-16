using EmlakOtomasyonu.Entities;

namespace EmlakOtomasyonu.Interfaces
{
    /// <summary>
    /// Temel CRUD işlemlerini tanımlayan generic repository arayüzü.
    /// </summary>
    /// <typeparam name="T">BaseEntity sınıfından türeyen varlık tipi.</typeparam>
    public interface IRepository<T> where T : BaseEntity
    {
        List<T> GetAll();
        T? GetById(int id);
        void Add(T entity);
        void Update(T entity);
        void Delete(int id);
    }
}
