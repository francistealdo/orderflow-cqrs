namespace OrderFlow.BuildingBlocks.Application.Persistence;

public interface IUnitOfWork
{
    /// <summary>Persists pending changes in the module and returns the number of entries written.</summary>
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
