namespace StudentManagementApp.Models
{
    // Every stored entity has an Id. The setter lets a repository assign the next Id on Add
    // (in Phase 3 the caller supplied the Id; here the store owns Id generation).
    public interface IEntity
    {
        int Id { get; set; }
    }
}
