// Task 4.2 - The Phase-3 repository contract (GetAll/GetById/Add/Update/Delete), reused as the storage seam.
using StudentManagementApp.Models;

namespace StudentManagementApp.Data
{
    /*
     * Same five operations as Phase 3's IRepository<T>. Two differences for this app:
     *  - writes apply immediately (there is no Unit of Work in a single-user console app);
     *  - Add assigns the Id, and Update/Delete report "not found" by returning false,
     *    so the service can turn that into a clean failure message.
     */
    public interface IRepository<T> where T : class, IEntity
    {
        IEnumerable<T> GetAll();
        T? GetById(int id);
        T Add(T entity);
        bool Update(T entity);
        bool Delete(int id);
    }
}
