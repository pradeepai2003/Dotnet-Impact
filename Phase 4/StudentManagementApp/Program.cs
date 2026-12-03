// Composition root: the ONLY place that knows which concrete classes are used.
//   dotnet run                    -> Microsoft DI container (Task 4.8)
//   dotnet run -- --manual        -> manual DI, everything new-ed by hand (Task 4.7)
//   dotnet run -- --dictionary    -> swap the repository implementation (works with either mode)
//   dotnet run -- --repo-test     -> throwaway check of the five repository operations (Task 4.2)
using Microsoft.Extensions.DependencyInjection;
using StudentManagementApp.Controllers;
using StudentManagementApp.Data;
using StudentManagementApp.Models;
using StudentManagementApp.Services;
using StudentManagementApp.Views;

namespace StudentManagementApp
{
    public class Program
    {
        public static void Main(string[] args)
        {
            bool useDictionary = args.Contains("--dictionary");

            if (args.Contains("--repo-test"))
            {
                RepositorySmokeTest.Run(new InMemoryRepository<Student>());
                return;
            }

            if (args.Contains("--manual"))
            {
                BuildManually(useDictionary).Run();
                return;
            }

            using ServiceProvider provider = BuildServiceProvider(useDictionary);
            provider.GetRequiredService<AppController>().Run();
        }

        // ---------------- Task 4.7: manual DI ----------------
        // Every dependency is created by hand, in dependency order: repo -> service -> controller.
        public static AppController BuildManually(bool useDictionary = false)
        {
            // THE ONE LINE that picks the storage. Swapping it changes nothing else in the app,
            // because the service only depends on IRepository<Student>.
            IRepository<Student> studentRepo = useDictionary ? new DictionaryRepository<Student>() : new InMemoryRepository<Student>();
            IRepository<Teacher> teacherRepo = useDictionary ? new DictionaryRepository<Teacher>() : new InMemoryRepository<Teacher>();
            SeedData.Seed(studentRepo, teacherRepo);

            ITransactionLog log = new TransactionLog(TimeProvider.System);
            IStudentService studentService = new StudentService(studentRepo, log);
            ITeacherService teacherService = new TeacherService(teacherRepo, log);

            return new AppController(
                new StudentController(studentService, new StudentView()),
                new TeacherController(teacherService, new TeacherView()),
                log,
                new MainMenuView());
        }

        // ---------------- Task 4.8: Microsoft DI container ----------------
        /*
         * LIFETIME CHOICES
         *  Singleton - IRepository<> and ITransactionLog HOLD STATE (the in-memory data and the history).
         *              There must be exactly one of each for the whole run; as Transient, every service
         *              would get its own empty list and saved students would "disappear".
         *              TimeProvider is a stateless shared clock, so Singleton too.
         *  Transient - services, views and controllers are stateless: everything they need is injected.
         *              A new instance per resolution is cheap and safe. Nothing Singleton depends on
         *              them, so there is no "captive dependency" problem.
         *  Scoped    - not used. A scope means "one unit of work", e.g. one HTTP request in ASP.NET Core.
         *              A console app has no natural scope; resolving Scoped services from the root
         *              provider would silently behave like Singleton. Scoped arrives with Web APIs
         *              (Phase 5+), where a DbContext lives for one request.
         */
        public static ServiceProvider BuildServiceProvider(bool useDictionary = false)
        {
            var services = new ServiceCollection();

            // Open generic registration: one line covers IRepository<Student> AND IRepository<Teacher>.
            services.AddSingleton(typeof(IRepository<>), useDictionary ? typeof(DictionaryRepository<>) : typeof(InMemoryRepository<>));
            services.AddSingleton(TimeProvider.System);
            services.AddSingleton<ITransactionLog, TransactionLog>();

            services.AddTransient<IStudentService, StudentService>();
            services.AddTransient<ITeacherService, TeacherService>();

            services.AddTransient<StudentView>();
            services.AddTransient<TeacherView>();
            services.AddTransient<MainMenuView>();

            services.AddTransient<StudentController>();
            services.AddTransient<TeacherController>();
            services.AddTransient<AppController>();

            // ValidateOnBuild: a missing registration fails here, at startup, not halfway through the menu.
            ServiceProvider provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
            SeedData.Seed(provider.GetRequiredService<IRepository<Student>>(), provider.GetRequiredService<IRepository<Teacher>>());
            return provider;
        }
    }
}
