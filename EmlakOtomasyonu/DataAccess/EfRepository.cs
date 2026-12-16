using System.Linq.Expressions;
using EmlakOtomasyonu.Entities;
using EmlakOtomasyonu.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace EmlakOtomasyonu.DataAccess
{
    /// <summary>
    /// Entity Framework Core tabanlı generic repository implementasyonu.
    /// </summary>
    public class EfRepository<T> : IRepository<T> where T : BaseEntity
    {
        protected readonly EmlakDbContext _context;
        protected readonly DbSet<T> _dbSet;

        public EfRepository(EmlakDbContext context)
        {
            ArgumentNullException.ThrowIfNull(context);
            _context = context;
            _dbSet = _context.Set<T>();
        }

        public List<T> GetAll()
        {
            return _dbSet.AsNoTracking().ToList();
        }

        public List<T> GetAll(params Expression<Func<T, object?>>[] includes)
        {
            return BuildQuery(includes).ToList();
        }

        public T? GetById(int id)
        {
            return _dbSet.AsNoTracking().FirstOrDefault(e => e.Id == id);
        }

        public T? GetById(int id, params Expression<Func<T, object?>>[] includes)
        {
            return BuildQuery(includes).FirstOrDefault(e => e.Id == id);
        }

        public IQueryable<T> Query(params Expression<Func<T, object?>>[] includes)
        {
            return BuildQuery(includes);
        }

        public void Add(T entity)
        {
            ArgumentNullException.ThrowIfNull(entity);

            if (entity.CreatedAt == default)
            {
                entity.CreatedAt = DateTime.Now;
            }

            _dbSet.Add(entity);
            _context.SaveChanges();
            _context.Entry(entity).State = EntityState.Detached;
        }

        public void Update(T entity)
        {
            ArgumentNullException.ThrowIfNull(entity);

            entity.UpdatedAt = DateTime.Now;

            var trackedEntry = _context.ChangeTracker
                .Entries<T>()
                .FirstOrDefault(e => e.Entity.Id == entity.Id);

            if (trackedEntry != null)
            {
                trackedEntry.CurrentValues.SetValues(entity);
                _context.SaveChanges();
                trackedEntry.State = EntityState.Detached;
            }
            else
            {
                _dbSet.Update(entity);
                _context.SaveChanges();
                _context.Entry(entity).State = EntityState.Detached;
            }
        }

        public void Delete(int id)
        {
            T? existing = _dbSet.Find(id);
            if (existing == null)
            {
                throw new KeyNotFoundException($"ID={id} olan kayıt bulunamadı.");
            }

            _dbSet.Remove(existing);
            _context.SaveChanges();
        }

        private IQueryable<T> BuildQuery(Expression<Func<T, object?>>[] includes)
        {
            IQueryable<T> query = _dbSet.AsNoTracking();
            foreach (var include in includes)
            {
                query = query.Include(include);
            }

            return query;
        }
    }
}
