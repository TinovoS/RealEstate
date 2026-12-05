using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace Identity.Api.Utilities;

/// <summary>Model state helpers.</summary>
public static class ModelStateDictionaryExtensions
{
    /// <summary>Adds errors grouped by key.</summary>
    public static void AddModelErrors(
        this ModelStateDictionary modelState,
        IReadOnlyDictionary<string, string[]> errors)
    {
        foreach (var (key, messages) in errors)
        {
            foreach (var message in messages)
            {
                modelState.AddModelError(key, message);
            }
        }
    }
}
