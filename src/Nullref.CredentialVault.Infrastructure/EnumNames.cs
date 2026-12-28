using System.ComponentModel.DataAnnotations;
using System.Reflection;

namespace Nullref.CredentialVault.Infrastructure;

/// <summary>The words a person reads for an enum value: its <c>[Display(Name)]</c>, or the member name when there is none.</summary>
public static class EnumNames
{
    public static string Display(Enum value)
        => value.GetType().GetField(value.ToString())?.GetCustomAttribute<DisplayAttribute>()?.Name ?? value.ToString();
}
