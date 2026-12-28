using Nullref.Common.ModelBases.Exceptions;
using Nullref.Common.ModelBases.Models;

namespace Nullref.CredentialVault.Infrastructure;

/// <summary>Throws the same 422 body a model's <c>Validate()</c> produces, for rules only a service can check.</summary>
public static class ValidationFailure
{
    public static Exception For(string field, string message)
        => new RequestValidationException(new Dictionary<string, IEnumerable<FieldErrorModel>>
        {
            [field] = [new FieldErrorModel { Message = message }],
        });
}
