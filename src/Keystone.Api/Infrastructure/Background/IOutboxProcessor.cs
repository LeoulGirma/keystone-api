namespace Keystone.Api.Infrastructure.Background;

public interface IOutboxProcessor
{
    Task ProcessOnceAsync(CancellationToken cancellationToken);
}
