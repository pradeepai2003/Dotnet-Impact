// Task 4.2 - Seed data: 3 students (and 2 teachers for the Task 4.10 slice).
using StudentManagementApp.Models;

namespace StudentManagementApp.Data
{
    public static class SeedData
    {
        public static IEnumerable<Student> Students() => new[]
        {
            new Student { Name = "Asha Rao", Age = 20, RollNumber = "CS101", Email = "asha@school.edu" },
            new Student { Name = "Ravi Kumar", Age = 22, RollNumber = "CS102", Email = "ravi@school.edu" },
            new Student { Name = "Meena Iyer", Age = 19, RollNumber = "CS103", Email = "meena@school.edu" }
        };

        public static IEnumerable<Teacher> Teachers() => new[]
        {
            new Teacher { Name = "Dr. Kavitha Nair", Email = "kavitha@school.edu", Designation = "Professor" },
            new Teacher { Name = "Arjun Menon", Email = "arjun@school.edu", Designation = "Lecturer" }
        };

        // Seeds directly through the repository, so the seed does not appear in the transaction log.
        public static void Seed(IRepository<Student> students, IRepository<Teacher> teachers)
        {
            foreach (Student s in Students()) students.Add(s);
            foreach (Teacher t in Teachers()) teachers.Add(t);
        }
    }
}
