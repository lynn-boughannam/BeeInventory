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
    public static void AddResult(this ModelStateDictionary modelState, Result result)
    {
        ArgumentNullException.ThrowIfNull(modelState);
        ArgumentNullException.ThrowIfNull(result);

        foreach (var error in result.Errors)
        {
            modelState.AddModelError(error.Field ?? string.Empty, error.Message);
        }
    }
}
