// Task 3.14 - IComparable<T> (natural order) vs IComparer<T> (alternative orders).
namespace InterfaceStaticSorting.Sorting
{
    /*
     * IComparable<T>  -> the type's ONE default ordering, defined inside the class.
     *                    List.Sort() with no arguments uses it.
     * IComparer<T>    -> any number of EXTERNAL orderings, each in its own class;
     *                    pass one to Sort(comparer) when you need a different order.
     * CompareTo/Compare return: < 0 (this first), 0 (equal), > 0 (other first).
     */
    public class Employee : IComparable<Employee>
    {
        public int Id { get; }
        public string Name { get; }
        public decimal Salary { get; }

        public Employee(int id, string name, decimal salary)
        {
            Id = id;
            Name = name;
            Salary = salary;
        }

        // Default order: salary ascending. null sorts first (framework convention).
        public int CompareTo(Employee? other) => other is null ? 1 : Salary.CompareTo(other.Salary);

        public override string ToString() => $"{Name} ({Salary:0})";
    }

    public class EmployeeNameComparer : IComparer<Employee>
    {
        public int Compare(Employee? x, Employee? y)
        {
            if (ReferenceEquals(x, y)) return 0;
            if (x is null) return -1;
            if (y is null) return 1;
            return string.Compare(x.Name, y.Name, StringComparison.OrdinalIgnoreCase);
        }
    }

    public static class EmployeeSortDemo
    {
        public static List<Employee> SampleEmployees() => new()
        {
            new(1, "Ravi", 55_000m),
            new(2, "Asha", 72_000m),
            new(3, "Meena", 48_000m),
            new(4, "Kiran", 91_000m),
            new(5, "Divya", 63_000m),
            new(6, "Arjun", 39_000m),
            new(7, "Sneha", 84_000m),
            new(8, "Vikram", 58_500m),
            new(9, "Lakshmi", 67_000m),
            new(10, "Bala", 45_000m)
        };

        public static void Run()
        {
            List<Employee> employees = SampleEmployees();

            employees.Sort();                                   // IComparable<Employee> -> by salary
            Console.WriteLine("By salary : " + string.Join(", ", employees));

            employees.Sort(new EmployeeNameComparer());         // IComparer<Employee> -> by name
            Console.WriteLine("By name   : " + string.Join(", ", employees));
        }
    }
}
