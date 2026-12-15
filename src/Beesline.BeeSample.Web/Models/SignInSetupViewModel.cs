using Beesline.BeeSample.Web.Infrastructure;

namespace Beesline.BeeSample.Web.Models;

/// <param name="TestSignIn">Test users may be used: Development, no Entra ID, request from this machine.</param>
public sealed record SignInSetupViewModel(bool TestSignIn, string ReturnUrl, IReadOnlyList<TestUser> Users);
