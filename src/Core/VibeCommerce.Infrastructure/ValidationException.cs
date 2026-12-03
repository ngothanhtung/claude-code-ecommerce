using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;

namespace VibeCommerce.Infrastructure;

public class ValidationException(Type target, IList<ValidationResult> validationResults) : Exception
{
    public IList<ValidationResult> ValidationResults { get; } = validationResults;

    public Type TargetType { get; } = target;

    public override string Message
    {
        get
        {
            return string.Concat(TargetType.ToString(), ": ", string.Join(';', ValidationResults.Select(x => $"{x.ErrorMessage}")));
        }
    }
}
