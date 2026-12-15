using Beesline.BeeSample.SharedKernel.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;

namespace Beesline.BeeSample.Web.Infrastructure;

/// <summary>
/// Turns the <see cref="PolicyDefinition"/>s that modules register into ASP.NET Core policies, so
/// [Authorize(Policy = IngredientsPolicies.Edit)] works without the module depending on ASP.NET Core.
/// </summary>
public sealed class ModulePolicies(IEnumerable<PolicyDefinition> definitions) : IConfigureOptions<AuthorizationOptions>
{
    public void Configure(AuthorizationOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        foreach (var definition in definitions)
        {
            options.AddPolicy(definition.Name, policy =>
            {
                policy.RequireAuthenticatedUser();
                if (definition.Roles.Count > 0)
                {
                    policy.RequireRole(definition.Roles);
                }
            });
        }
    }
}
