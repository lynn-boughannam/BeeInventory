using Beesline.BeeSample.SharedKernel.Results;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace Beesline.BeeSample.Web.Infrastructure;

/// <summary>Puts a failed <see cref="Result"/> on the form (FEATURE_STANDARD §3).</summary>
public static class ResultExtensions
{
    /// <summary>
    /// Each error goes next to its field when it names one (the command property name, which matches the
    /// form view model), otherwise to the top of the form.
    /// </summary>
    /// <param name="prefix">The name of the bound property the fields sit under, for example "Filter" for Filter.ReceivedTo.</param>
    public static void AddResult(this ModelStateDictionary modelState, Result result, string? prefix = null)
    {
        ArgumentNullException.ThrowIfNull(modelState);
        ArgumentNullException.ThrowIfNull(result);

        foreach (var error in result.Errors)
        {
            var key = error.Field is null ? string.Empty : prefix is null ? error.Field : $"{prefix}.{error.Field}";
            modelState.AddModelError(key, error.Message);
        }
    }
}
