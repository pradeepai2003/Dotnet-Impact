// Task 4.2 - "Throwaway Main() test": exercises all five repository operations on the seeded store.
// Run with:  dotnet run -- --repo-test
using StudentManagementApp.Models;

namespace StudentManagementApp.Data
{
    public static class RepositorySmokeTest
    {
        public static void Run(IRepository<Student> repo)
        {
            foreach (Student s in SeedData.Students()) repo.Add(s);
            Console.WriteLine($"GetAll   -> {repo.GetAll().Count()} students: {string.Join(", ", repo.GetAll().Select(s => s.Name))}");
            Console.WriteLine($"GetById  -> 2 = {repo.GetById(2)?.Name}");

            Student added = repo.Add(new Student { Name = "Kiran Das", Age = 21, RollNumber = "CS104", Email = "kiran@school.edu" });
            Console.WriteLine($"Add      -> new Id {added.Id}, count {repo.GetAll().Count()}");

            bool updated = repo.Update(new Student { Id = added.Id, Name = "Kiran Das", Age = 23, RollNumber = "CS104", Email = "kiran@school.edu" });
            Console.WriteLine($"Update   -> {updated}, age now {repo.GetById(added.Id)?.Age}");

            Console.WriteLine($"Delete   -> {repo.Delete(added.Id)}, count {repo.GetAll().Count()}");
            Console.WriteLine($"Missing  -> GetById(99) null: {repo.GetById(99) is null}, Update(99): {repo.Update(new Student { Id = 99 })}, Delete(99): {repo.Delete(99)}");
        }
    }
}
