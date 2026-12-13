using System.Diagnostics.CodeAnalysis;
using System.Linq.Expressions;
using Microsoft.Extensions.ObjectPool;

namespace Gachnang.Core.Extensions;

/// <summary>Extensions for <see cref="Expression" />.</summary>
public static class ExpressionExtensions
{
    private static readonly ObjectPool<OrderingMethodFinder> OrderingMethodFinderPool
        = new DefaultObjectPool<OrderingMethodFinder>(new DefaultPooledObjectPolicy<OrderingMethodFinder>());

    /// <summary>Retrieves a list of method call expressions that represent ordering methods from a given expression.</summary>
    /// <param name="expression">The expression from which to extract ordering method calls.</param>
    public static bool HasOrderingMethods(this Expression expression)
    {
        OrderingMethodFinder visitor = OrderingMethodFinderPool.Get();
        try
        {
            visitor.OrderingMethodFound = false;
            visitor.Visit(expression);
            return visitor.OrderingMethodFound;
        }
        finally
        {
            OrderingMethodFinderPool.Return(visitor);
        }
    }

    /// <summary>Identifies if an ordering method (OrderBy or ThenBy) is present in a given expression tree.</summary>
    private sealed class OrderingMethodFinder : ExpressionVisitor
    {
        public bool OrderingMethodFound { get; set; }

        [return: NotNullIfNotNull("node")]
        public override Expression? Visit(Expression? node)
        {
            // faster end visitation
            return OrderingMethodFound ? node : base.Visit(node);
        }

        protected override Expression VisitMethodCall(MethodCallExpression node)
        {
            // faster end visitation
            if (OrderingMethodFound)
            {
                return node;
            }

            // check the method
            string name = node.Method.Name;
            if (node.Method.DeclaringType == typeof(Queryable) &&
                (name.StartsWith(nameof(Queryable.OrderBy), StringComparison.Ordinal) ||
                    name.StartsWith(nameof(Queryable.ThenBy), StringComparison.Ordinal)))
            {
                OrderingMethodFound = true;
                return node;
            }

            // not found, search further
            return base.VisitMethodCall(node);
        }
    }
}
