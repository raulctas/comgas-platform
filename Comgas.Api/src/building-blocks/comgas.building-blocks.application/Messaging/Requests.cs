namespace Comgas.BuildingBlocks.Application.Messaging;

#pragma warning disable CA1040 // Las interfaces marcadoras dicen al mediator qué handler buscar.

/// <summary>Command sin resultado.</summary>
public interface ICommand;

/// <summary>Command que devuelve un resultado (normalmente un DTO).</summary>
public interface ICommand<TResult>;

public interface IQuery<TResult>;

#pragma warning restore CA1040

/// <summary>Command que no se repite con la misma clave (CON-06): la segunda vez devuelve el resultado de la primera.</summary>
public interface IIdempotentCommand
{
    Guid IdempotencyKey { get; }
}

public abstract record Command : ICommand;

public abstract record Command<TResult> : ICommand<TResult>;

public abstract record Query<TResult> : IQuery<TResult>;
