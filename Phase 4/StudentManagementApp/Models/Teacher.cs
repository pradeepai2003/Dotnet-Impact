// Task 4.1 - Teacher model: data only.
namespace StudentManagementApp.Models
{
    public class Teacher : IEntity
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Designation { get; set; } = string.Empty;
    }
}
