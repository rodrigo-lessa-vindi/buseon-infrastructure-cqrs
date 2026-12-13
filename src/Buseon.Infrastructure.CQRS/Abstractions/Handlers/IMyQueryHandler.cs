using Buseon.Infrastructure.Abstractions;

namespace Buseon.Infrastructure.CQRS.Abstractions.Handlers;

/// <summary>Handles a query and returns its result.</summary>
public interface IMyQueryHandler<in TQuery, TResult> : IMyRequestHandler<TQuery, TResult>
    where TQuery : IMyQuery<TResult>;
