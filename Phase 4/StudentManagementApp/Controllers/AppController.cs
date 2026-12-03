// Top-level controller: main menu that switches between the student and teacher slices (Task 4.10)
// and shows the transaction log (Task 4.9).
using StudentManagementApp.Services;
using StudentManagementApp.Views;

namespace StudentManagementApp.Controllers
{
    public class AppController
    {
        private readonly StudentController _students;
        private readonly TeacherController _teachers;
        private readonly ITransactionLog _log;
        private readonly MainMenuView _view;

        public AppController(StudentController students, TeacherController teachers, ITransactionLog log, MainMenuView view)
        {
            _students = students ?? throw new ArgumentNullException(nameof(students));
            _teachers = teachers ?? throw new ArgumentNullException(nameof(teachers));
            _log = log ?? throw new ArgumentNullException(nameof(log));
            _view = view ?? throw new ArgumentNullException(nameof(view));
        }

        public void Run()
        {
            while (true)
            {
                string? choice = _view.ShowMenu()?.Trim();
                switch (choice)
                {
                    case null or "0":
                        _view.ShowGoodbye();
                        return;
                    case "1":
                        _students.Run();
                        break;
                    case "2":
                        _teachers.Run();
                        break;
                    case "3":
                        _view.ShowTransactionLog(_log.Entries);
                        break;
                    default:
                        _view.ShowInvalidChoice(choice);
                        break;
                }
            }
        }
    }
}
