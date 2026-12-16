using Adnc.Shared;

namespace Adnc.Shared.Domain;

public abstract class DomainException : Exception
{
    protected DomainException(string message, string category) : base(message)
    {
        Data[ExceptionMetadata.CategoryDataKey] = category;
    }
}

public sealed class DomainValidationException(string message) : DomainException(message, ExceptionMetadata.ValidationCategory)
{ }

public sealed class DomainRuleException(string message) : DomainException(message, ExceptionMetadata.RuleCategory)
{ }
