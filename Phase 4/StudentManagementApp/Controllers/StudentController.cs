// Task 4.6 - Controller = orchestration only: read the choice -> call the service -> hand the result
// to the view. It never formats text (no Console calls, no string building) and never touches the
// list or repository directly - it only knows IStudentService and StudentView.
using StudentManagementApp.Services;
using StudentManagementApp.Views;

namespace StudentManagementApp.Controllers
{
    public class StudentController
    {
        private readonly IStudentService _service;
        private readonly StudentView _view;

        public StudentController(IStudentService service, StudentView view)
        {
            _service = service ?? throw new ArgumentNullException(nameof(service));
            _view = view ?? throw new ArgumentNullException(nameof(view));
        }

        public void Run()
        {
            while (true)
            {
                string? choice = _view.ShowMenu()?.Trim();
                switch (choice)
                {
                    case null or "0":            // null = input ended
                        return;
                    case "1":
                        _view.PrintStudents(_service.GetAll());
                        break;
                    case "2":
                        View();
                        break;
                    case "3":
                        _view.ShowResult(_service.AddStudent(_view.PromptForStudent()));
                        break;
                    case "4":
                        Update();
                        break;
                    case "5":
                        Delete();
                        break;
                    default:
                        _view.ShowInvalidChoice(choice);
                        break;
                }
            }
        }

        private void View()
        {
            int? id = _view.PromptForId("view");
            if (id is null) { _view.ShowInvalidId(); return; }

            var result = _service.GetById(id.Value);
            if (result.Success) _view.PrintStudent(result.Value!);
            else _view.ShowResult(result);
        }

        private void Update()
        {
            int? id = _view.PromptForId("update");
            if (id is null) { _view.ShowInvalidId(); return; }

            var current = _service.GetById(id.Value);
            if (!current.Success) { _view.ShowResult(current); return; }

            _view.PrintStudent(current.Value!);
            _view.ShowResult(_service.UpdateStudent(id.Value, _view.PromptForStudent()));
        }

        private void Delete()
        {
            int? id = _view.PromptForId("delete");
            if (id is null) { _view.ShowInvalidId(); return; }

            _view.ShowResult(_service.DeleteStudent(id.Value));
        }
    }
}
