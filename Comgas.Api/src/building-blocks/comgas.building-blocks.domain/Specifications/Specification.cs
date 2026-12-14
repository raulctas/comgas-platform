using System.Linq.Expressions;

namespace Comgas.BuildingBlocks.Domain.Specifications;

/// <summary>
/// Regla de negocio que se puede evaluar en memoria (IsSatisfiedBy) o traducir a SQL (ToExpression).
/// </summary>
public abstract class Specification<T>
{
    private Func<T, bool>? _compiled;

    public abstract Expression<Func<T, bool>> ToExpression();

    public bool IsSatisfiedBy(T candidate) => (_compiled ??= ToExpression().Compile())(candidate);

    public Specification<T> And(Specification<T> other)
    {
        ArgumentNullException.ThrowIfNull(other);
        return new CombinedSpecification<T>(this, other, Expression.AndAlso);
    }

    public Specification<T> Or(Specification<T> other)
    {
        ArgumentNullException.ThrowIfNull(other);
        return new CombinedSpecification<T>(this, other, Expression.OrElse);
    }

    public Specification<T> Not() => new NotSpecification<T>(this);
}

internal sealed class CombinedSpecification<T>(
    Specification<T> left,
    Specification<T> right,
    Func<Expression, Expression, BinaryExpression> combine) : Specification<T>
{
    public override Expression<Func<T, bool>> ToExpression()
    {
        var leftExpression = left.ToExpression();
        var rightExpression = right.ToExpression();
        var parameter = Expression.Parameter(typeof(T), "candidate");
        var body = combine(
            ParameterReplacer.Replace(leftExpression.Body, leftExpression.Parameters[0], parameter),
            ParameterReplacer.Replace(rightExpression.Body, rightExpression.Parameters[0], parameter));
        return Expression.Lambda<Func<T, bool>>(body, parameter);
    }
}

internal sealed class NotSpecification<T>(Specification<T> inner) : Specification<T>
{
    public override Expression<Func<T, bool>> ToExpression()
    {
        var innerExpression = inner.ToExpression();
        return Expression.Lambda<Func<T, bool>>(Expression.Not(innerExpression.Body), innerExpression.Parameters);
    }
}

internal sealed class ParameterReplacer(ParameterExpression from, ParameterExpression to) : ExpressionVisitor
{
    public static Expression Replace(Expression expression, ParameterExpression from, ParameterExpression to) =>
        new ParameterReplacer(from, to).Visit(expression);

    protected override Expression VisitParameter(ParameterExpression node) => node == from ? to : base.VisitParameter(node);
}
