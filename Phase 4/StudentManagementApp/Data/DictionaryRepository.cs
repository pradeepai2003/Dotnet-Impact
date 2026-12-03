// Task 4.7 - A second IRepository<T> implementation, used to prove the repository can be swapped
// by changing one line in Program.cs. Same behaviour, different storage (SortedDictionary keyed by Id).
using StudentManagementApp.Models;

namespace StudentManagementApp.Data
{
    public class DictionaryRepository<T> : IRepository<T> where T : class, IEntity
    {
        private readonly SortedDictionary<int, T> _items = new();
        private int _nextId = 1;

        public IEnumerable<T> GetAll() => _items.Values.ToList();   // already ordered by Id

        public T? GetById(int id) => _items.TryGetValue(id, out T? entity) ? entity : null;

        public T Add(T entity)
        {
            ArgumentNullException.ThrowIfNull(entity);
            entity.Id = _nextId++;
            _items[entity.Id] = entity;
            return entity;
        }

        public bool Update(T entity)
        {
            ArgumentNullException.ThrowIfNull(entity);
            if (!_items.ContainsKey(entity.Id))
                return false;
            _items[entity.Id] = entity;
            return true;
        }

        public bool Delete(int id) => _items.Remove(id);
    }
}
