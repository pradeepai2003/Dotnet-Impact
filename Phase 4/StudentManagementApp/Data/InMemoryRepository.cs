// Task 4.2 - In-memory List<T> store behind IRepository<T>.
using StudentManagementApp.Models;

namespace StudentManagementApp.Data
{
    public class InMemoryRepository<T> : IRepository<T> where T : class, IEntity
    {
        private readonly List<T> _items = new();
        private int _nextId = 1;

        public IEnumerable<T> GetAll() => _items.OrderBy(e => e.Id).ToList();   // a copy: callers can't edit the store

        public T? GetById(int id) => _items.FirstOrDefault(e => e.Id == id);

        public T Add(T entity)
        {
            ArgumentNullException.ThrowIfNull(entity);
            entity.Id = _nextId++;
            _items.Add(entity);
            return entity;
        }

        public bool Update(T entity)
        {
            ArgumentNullException.ThrowIfNull(entity);
            int index = _items.FindIndex(e => e.Id == entity.Id);
            if (index < 0)
                return false;
            _items[index] = entity;
            return true;
        }

        public bool Delete(int id) => _items.RemoveAll(e => e.Id == id) > 0;
    }
}
