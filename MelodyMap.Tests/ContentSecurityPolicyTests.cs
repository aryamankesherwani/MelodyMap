using MelodyMap.Web.Services;

namespace MelodyMap.Tests;

public class ContentSecurityPolicyTests
{
    [Fact]
    public void Build_DoesNotAllowUnsafeInlineOrEval()
    {
        var policy = ContentSecurityPolicy.Build();

        Assert.DoesNotContain("'unsafe-inline'", policy, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("'unsafe-eval'", policy, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Build_ContainsNoBareWildcard()
    {
        var policy = ContentSecurityPolicy.Build();
        var tokens = policy
            .Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .SelectMany(directive => directive.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));

        Assert.DoesNotContain("*", tokens);
    }

    [Fact]
    public void Build_DisablesScriptsAndFrameAncestors()
    {
        var policy = ContentSecurityPolicy.Build();
        var directives = policy
            .Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        Assert.Contains("script-src 'none'", directives);
        Assert.Contains("frame-ancestors 'none'", directives);
    }
}
