using Adnc.Infra.Core.Guard;
using Mapster;

namespace Adnc.Shared.Application.Mapper.Mapster;

public sealed class MapsterObject(TypeAdapterConfig config) : IObjectMapper
{
    public TDestination Map<TDestination>(object source)
    {
        ArgumentNullException.ThrowIfNull(source, nameof(source));
        return source.Adapt<TDestination>(config);
    }

    public TDestination Map<TSource, TDestination>(TSource source)
        where TSource : class
        where TDestination : class
    {
        ArgumentNullException.ThrowIfNull(source, nameof(source));
        return source.Adapt<TSource, TDestination>(config);
    }

    public TDestination Map<TSource, TDestination>(TSource source, TDestination destination)
        where TSource : class
        where TDestination : class
    {
        ArgumentNullException.ThrowIfNull(source, nameof(source));
        ArgumentNullException.ThrowIfNull(destination, nameof(destination));
        return source.Adapt(destination, config);
    }

    public TDestination Map<TDestination>(object source, long id)
        where TDestination : Entity
    {
        ArgumentNullException.ThrowIfNull(source, nameof(source));
        Checker.Argument.ThrowIfLEZero(id, nameof(id));
        var destination = source.Adapt<TDestination>(config);
        destination.Id = id;
        return destination;
    }
}
