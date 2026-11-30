// Task 3.8 - Entities stored by the repositories.
namespace StrategyRepositoryAdapter.Repository
{
    public interface IEntity
    {
        int Id { get; }
    }

    public record Student(int Id, string Name, string Email) : IEntity;

    public record Course(int Id, string Title, int Credits) : IEntity;
}
