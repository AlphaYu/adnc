using System.Reflection;
using Microsoft.EntityFrameworkCore.Query;

namespace Adnc.Infra.Repository.EfCore.Internal;

[Obsolete("Use EF Core UpdateSettersBuilder.SetProperty directly.")]
public static class ExpressionHelper
{
    [Obsolete("Use EF Core UpdateSettersBuilder.SetProperty directly.")]
    public static Action<UpdateSettersBuilder<TEntity>> ConvertToSetPropertyCalls<TEntity>(Expression<Func<TEntity, TEntity>> expression)
    {
        if (expression.Body is MemberInitExpression memberInitExpression)
        {
            return setter =>
            {
                foreach (var item in memberInitExpression.Bindings)
                {
                    if (item is not MemberAssignment assignment)
                    {
                        continue;
                    }

                    var propertyInfo = (PropertyInfo)assignment.Member;
                    var propertyParameter = expression.Parameters[0];
                    var propertyAccess = Expression.Property(propertyParameter, propertyInfo);
                    var propertyExpression = Expression.Lambda(propertyAccess, propertyParameter);
                    var valueExpression = Expression.Lambda(assignment.Expression, propertyParameter);

                    var setPropertyMethod = typeof(UpdateSettersBuilder<TEntity>)
                        .GetMethods()
                        .Where(method => method.Name == "SetProperty"
                            && method.IsGenericMethodDefinition
                            && method.GetParameters().Length == 2)
                        .First();

                    setPropertyMethod = setPropertyMethod.MakeGenericMethod(propertyInfo.PropertyType);
                    setPropertyMethod.Invoke(setter, [propertyExpression, valueExpression]);
                }
            };
        }

        return _ => { };
    }
}
