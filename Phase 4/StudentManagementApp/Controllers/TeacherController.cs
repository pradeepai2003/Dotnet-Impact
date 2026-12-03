// Task 4.10 - Teacher controller: same orchestration-only rules as StudentController.
using StudentManagementApp.Services;
using StudentManagementApp.Views;

namespace StudentManagementApp.Controllers
{
    public class TeacherController
    {
        private readonly ITeacherService _service;
        private readonly TeacherView _view;

        public TeacherController(ITeacherService service, TeacherView view)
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
                    case null or "0":
                        return;
                    case "1":
                        _view.PrintTeachers(_service.GetAll());
                        break;
                    case "2":
                        View();
                        break;
                    case "3":
                        _view.ShowResult(_service.AddTeacher(_view.PromptForTeacher()));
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
            if (result.Success) _view.PrintTeacher(result.Value!);
            else _view.ShowResult(result);
        }

        private void Update()
        {
            int? id = _view.PromptForId("update");
            if (id is null) { _view.ShowInvalidId(); return; }

            var current = _service.GetById(id.Value);
            if (!current.Success) { _view.ShowResult(current); return; }

            _view.PrintTeacher(current.Value!);
            _view.ShowResult(_service.UpdateTeacher(id.Value, _view.PromptForTeacher()));
        }

        private void Delete()
        {
            int? id = _view.PromptForId("delete");
            if (id is null) { _view.ShowInvalidId(); return; }

            _view.ShowResult(_service.DeleteTeacher(id.Value));
        }
    }
}
