using StudentManagementApp.Controllers;
using StudentManagementApp.Models;
using StudentManagementApp.Services;
using StudentManagementApp.Views;

namespace StudentManagementApp.Tests
{
    // Task 4.5 - views: presentation only
    public class ViewTests
    {
        private static readonly Student Asha = new() { Id = 1, Name = "Asha Rao", Age = 20, RollNumber = "CS101", Email = "asha@school.edu" };

        [Fact]
        public void StudentView_ShowMenu_PrintsOptions_AndReturnsChoice()
        {
            string? choice = null;
            string output = ConsoleCapture.Run(() => choice = new StudentView().ShowMenu(), "3\n");

            Assert.Equal("3", choice);
            Assert.Contains("3. Add student", output);
            Assert.Contains("0. Back", output);
        }

        [Fact]
        public void StudentView_PrintStudents_DrawsATable()
        {
            string[] lines = ConsoleCapture.Lines(ConsoleCapture.Run(() => new StudentView().PrintStudents(new[] { Asha })));

            Assert.Equal("+----+----------+-----+---------+-----------------+", lines[0]);
            Assert.Equal("| Id | Name     | Age | Roll No | Email           |", lines[1]);
            Assert.Equal("| 1  | Asha Rao | 20  | CS101   | asha@school.edu |", lines[3]);
            Assert.Equal("1 student(s).", lines[5]);
        }

        [Fact]
        public void StudentView_PrintStudents_Empty()
        {
            Assert.Contains("No students found.", ConsoleCapture.Run(() => new StudentView().PrintStudents(Array.Empty<Student>())));
        }

        [Fact]
        public void StudentView_PromptForStudent_ReturnsRawInput_UnparsableAgeIsNull()
        {
            StudentRequest? good = null, bad = null;
            ConsoleCapture.Run(() => good = new StudentView().PromptForStudent(), "Kiran\n21\nCS104\nk@x.edu\n");
            ConsoleCapture.Run(() => bad = new StudentView().PromptForStudent(), "Kiran\nabc\nCS104\nk@x.edu\n");

            Assert.Equal(new StudentRequest("Kiran", 21, "CS104", "k@x.edu"), good);
            Assert.Null(bad!.Age);
        }

        [Fact]
        public void StudentView_PromptForId_And_Messages()
        {
            int? id = null, none = 0;
            ConsoleCapture.Run(() => id = new StudentView().PromptForId("delete"), "7\n");
            ConsoleCapture.Run(() => none = new StudentView().PromptForId("delete"), "x\n");
            string output = ConsoleCapture.Run(() =>
            {
                var v = new StudentView();
                v.ShowInvalidId();
                v.ShowInvalidChoice("9");
                v.ShowMessage("hello");
                v.ShowResult(OperationResult.Ok("Saved."));
                v.ShowResult(OperationResult.Fail("Not saved.", new[] { "Name is required." }));
            });

            Assert.Equal(7, id);
            Assert.Null(none);
            Assert.Contains("Please enter a numeric Id.", output);
            Assert.Contains("'9' is not a valid option.", output);
            Assert.Contains("hello", output);
            Assert.Contains("[OK] Saved.", output);
            Assert.Contains("[ERROR] Not saved.", output);
            Assert.Contains("   - Name is required.", output);
        }

        [Fact]
        public void TeacherView_AllMethods()
        {
            var teacher = new Teacher { Id = 1, Name = "Arjun", Email = "a@x.edu", Designation = "Lecturer" };
            TeacherRequest? request = null;
            int? id = null;
            string? choice = null;

            string output = ConsoleCapture.Run(() =>
            {
                var v = new TeacherView();
                choice = v.ShowMenu();
                v.PrintTeachers(Array.Empty<Teacher>());
                v.PrintTeacher(teacher);
                request = v.PromptForTeacher();
                id = v.PromptForId("view");
                v.ShowInvalidId();
                v.ShowInvalidChoice("x");
                v.ShowMessage("msg");
                v.ShowResult(OperationResult.Fail("bad", new[] { "e1" }));
            }, "2\nNeha\nn@x.edu\nProfessor\n5\n");

            Assert.Equal("2", choice);
            Assert.Equal(new TeacherRequest("Neha", "n@x.edu", "Professor"), request);
            Assert.Equal(5, id);
            Assert.Contains("No teachers found.", output);
            Assert.Contains("| 1  | Arjun | a@x.edu | Lecturer    |", output);
            Assert.Contains("[ERROR] bad", output);
        }

        [Fact]
        public void MainMenuView_LogAndMessages()
        {
            var entries = new[] { new TransactionEntry(1, new DateTimeOffset(2026, 12, 3, 10, 15, 0, TimeSpan.Zero), "ADD", "Student", 4, "Kiran") };
            string? choice = null;

            string output = ConsoleCapture.Run(() =>
            {
                var v = new MainMenuView();
                choice = v.ShowMenu();
                v.ShowTransactionLog(Array.Empty<TransactionEntry>());
                v.ShowTransactionLog(entries);
                v.ShowInvalidChoice("7");
                v.ShowGoodbye();
            }, "3\n");

            Assert.Equal("3", choice);
            Assert.Contains("3. View transaction log", output);
            Assert.Contains("Transaction log is empty.", output);
            Assert.Contains("| 1 | 10:15:00 | ADD    | Student | 4  | Kiran   |", output);
            Assert.Contains("'7' is not a valid option.", output);
            Assert.Contains("Goodbye!", output);
        }

        [Fact]
        public void ConsoleUi_PromptReturnsNull_WhenInputEnds()
        {
            string? value = "x";
            ConsoleCapture.Run(() => value = ConsoleUi.Prompt("Name"), "");
            Assert.Null(value);
        }
    }

    // Task 4.6 - controllers orchestrate: mocked service + real view driven by scripted input.
    public class ControllerTests
    {
        private static readonly Student Asha = new() { Id = 1, Name = "Asha Rao", Age = 20, RollNumber = "CS101", Email = "asha@school.edu" };
        private readonly Mock<IStudentService> _service = new();

        private string RunStudents(string input) =>
            ConsoleCapture.Run(() => new StudentController(_service.Object, new StudentView()).Run(), input);

        [Fact]
        public void List_CallsServiceAndHandsResultToView()
        {
            _service.Setup(s => s.GetAll()).Returns(new[] { Asha });

            string output = RunStudents("1\n0\n");

            _service.Verify(s => s.GetAll(), Times.Once);
            Assert.Contains("| 1  | Asha Rao |", output);
        }

        [Fact]
        public void Add_PassesPromptedRequestToService()
        {
            _service.Setup(s => s.AddStudent(It.IsAny<StudentRequest>()))
                    .Returns(OperationResult<Student>.Ok(Asha, "Student Asha Rao added with Id 1."));

            string output = RunStudents("3\nAsha Rao\n20\nCS101\nasha@school.edu\n0\n");

            _service.Verify(s => s.AddStudent(new StudentRequest("Asha Rao", 20, "CS101", "asha@school.edu")), Times.Once);
            Assert.Contains("[OK] Student Asha Rao added with Id 1.", output);
        }

        [Fact]
        public void Add_FailureIsShownWithErrors()
        {
            _service.Setup(s => s.AddStudent(It.IsAny<StudentRequest>()))
                    .Returns(OperationResult<Student>.Fail("Student was not added.", new[] { "Roll number CS101 already exists." }));

            string output = RunStudents("3\nX\n20\nCS101\nx@y\n0\n");

            Assert.Contains("[ERROR] Student was not added.", output);
            Assert.Contains("- Roll number CS101 already exists.", output);
        }

        [Fact]
        public void View_FoundMissingAndInvalidId()
        {
            _service.Setup(s => s.GetById(1)).Returns(OperationResult<Student>.Ok(Asha, "Found"));
            _service.Setup(s => s.GetById(9)).Returns(OperationResult<Student>.Fail("Student with Id 9 was not found."));

            string output = RunStudents("2\n1\n2\n9\n2\nabc\n0\n");

            Assert.Contains("| 1  | Asha Rao |", output);
            Assert.Contains("[ERROR] Student with Id 9 was not found.", output);
            Assert.Contains("Please enter a numeric Id.", output);
        }

        [Fact]
        public void Update_ShowsCurrentThenSavesNewValues()
        {
            _service.Setup(s => s.GetById(1)).Returns(OperationResult<Student>.Ok(Asha, "Found"));
            _service.Setup(s => s.UpdateStudent(1, It.IsAny<StudentRequest>())).Returns(OperationResult<Student>.Ok(Asha, "Student 1 updated."));

            string output = RunStudents("4\n1\nAsha R\n21\nCS101\na@x.edu\n0\n");

            _service.Verify(s => s.UpdateStudent(1, new StudentRequest("Asha R", 21, "CS101", "a@x.edu")), Times.Once);
            Assert.Contains("[OK] Student 1 updated.", output);
        }

        [Fact]
        public void Update_MissingOrInvalidId_NeverCallsUpdate()
        {
            _service.Setup(s => s.GetById(9)).Returns(OperationResult<Student>.Fail("Student with Id 9 was not found."));

            string output = RunStudents("4\n9\n4\nzz\n0\n");

            _service.Verify(s => s.UpdateStudent(It.IsAny<int>(), It.IsAny<StudentRequest>()), Times.Never);
            Assert.Contains("not found", output);
            Assert.Contains("Please enter a numeric Id.", output);
        }

        [Fact]
        public void Delete_ValidAndInvalidId()
        {
            _service.Setup(s => s.DeleteStudent(1)).Returns(OperationResult.Ok("Student Asha Rao deleted."));

            string output = RunStudents("5\n1\n5\nq\n0\n");

            _service.Verify(s => s.DeleteStudent(1), Times.Once);
            Assert.Contains("[OK] Student Asha Rao deleted.", output);
            Assert.Contains("Please enter a numeric Id.", output);
        }

        [Fact]
        public void InvalidChoice_And_EndOfInput_AreHandled()
        {
            string output = RunStudents("9\n");   // then input ends -> loop exits
            Assert.Contains("'9' is not a valid option.", output);
            _service.VerifyNoOtherCalls();
        }

        [Fact]
        public void TeacherController_RoutesEveryOption()
        {
            var service = new Mock<ITeacherService>();
            var teacher = new Teacher { Id = 1, Name = "Arjun", Email = "a@x.edu", Designation = "Lecturer" };
            service.Setup(s => s.GetAll()).Returns(new[] { teacher });
            service.Setup(s => s.GetById(1)).Returns(OperationResult<Teacher>.Ok(teacher, "Found"));
            service.Setup(s => s.GetById(9)).Returns(OperationResult<Teacher>.Fail("Teacher with Id 9 was not found."));
            service.Setup(s => s.AddTeacher(It.IsAny<TeacherRequest>())).Returns(OperationResult<Teacher>.Ok(teacher, "added"));
            service.Setup(s => s.UpdateTeacher(1, It.IsAny<TeacherRequest>())).Returns(OperationResult<Teacher>.Ok(teacher, "updated"));
            service.Setup(s => s.DeleteTeacher(1)).Returns(OperationResult.Ok("deleted"));

            string input = "1\n2\n1\n2\n9\n2\nx\n3\nN\nn@x\nD\n4\n1\nN\nn@x\nD\n4\n9\n4\nx\n5\n1\n5\nx\n8\n0\n";
            string output = ConsoleCapture.Run(() => new TeacherController(service.Object, new TeacherView()).Run(), input);

            service.Verify(s => s.AddTeacher(new TeacherRequest("N", "n@x", "D")), Times.Once);
            service.Verify(s => s.UpdateTeacher(1, It.IsAny<TeacherRequest>()), Times.Once);
            service.Verify(s => s.DeleteTeacher(1), Times.Once);
            Assert.Contains("[OK] added", output);
            Assert.Contains("[OK] updated", output);
            Assert.Contains("[OK] deleted", output);
            Assert.Contains("Teacher with Id 9 was not found.", output);
            Assert.Contains("'8' is not a valid option.", output);
        }

        [Fact]
        public void AppController_SwitchesSlices_AndShowsLog()
        {
            var log = new TransactionLog(TimeProvider.System);
            log.Record("ADD", "Student", 4, "Kiran");
            var teachers = new Mock<ITeacherService>();
            teachers.Setup(s => s.GetAll()).Returns(Array.Empty<Teacher>());
            _service.Setup(s => s.GetAll()).Returns(Array.Empty<Student>());

            var app = new AppController(
                new StudentController(_service.Object, new StudentView()),
                new TeacherController(teachers.Object, new TeacherView()),
                log, new MainMenuView());

            string output = ConsoleCapture.Run(app.Run, "1\n1\n0\n2\n1\n0\n3\nx\n0\n");

            Assert.Contains("No students found.", output);
            Assert.Contains("No teachers found.", output);
            Assert.Contains("| ADD    | Student | 4  | Kiran   |", output);
            Assert.Contains("'x' is not a valid option.", output);
            Assert.Contains("Goodbye!", output);
        }

        [Fact]
        public void Controllers_RejectNullDependencies()
        {
            var sv = new StudentView();
            var tv = new TeacherView();
            var log = new TransactionLog(TimeProvider.System);
            var sc = new StudentController(_service.Object, sv);
            var tc = new TeacherController(new Mock<ITeacherService>().Object, tv);

            Assert.Throws<ArgumentNullException>(() => new StudentController(null!, sv));
            Assert.Throws<ArgumentNullException>(() => new StudentController(_service.Object, null!));
            Assert.Throws<ArgumentNullException>(() => new TeacherController(null!, tv));
            Assert.Throws<ArgumentNullException>(() => new TeacherController(new Mock<ITeacherService>().Object, null!));
            Assert.Throws<ArgumentNullException>(() => new AppController(null!, tc, log, new MainMenuView()));
            Assert.Throws<ArgumentNullException>(() => new AppController(sc, null!, log, new MainMenuView()));
            Assert.Throws<ArgumentNullException>(() => new AppController(sc, tc, null!, new MainMenuView()));
            Assert.Throws<ArgumentNullException>(() => new AppController(sc, tc, log, null!));
        }

        [Fact]
        public void Controllers_DependOnlyOnServiceAndView_NotOnRepositories()
        {
            // "Done when: the controller never touches the list directly."
            foreach (Type t in new[] { typeof(StudentController), typeof(TeacherController) })
            {
                Type[] deps = t.GetConstructors().Single().GetParameters().Select(p => p.ParameterType).ToArray();
                Assert.DoesNotContain(deps, d => d.IsGenericType && d.Name.StartsWith("IRepository"));
                Assert.All(t.GetFields(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic),
                    f => Assert.False(f.FieldType.IsGenericType && f.FieldType.GetGenericTypeDefinition() == typeof(List<>)));
            }
        }
    }
}
