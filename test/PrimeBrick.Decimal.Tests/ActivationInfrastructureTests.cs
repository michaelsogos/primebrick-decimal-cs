using System;
using Xunit;

namespace PrimeBrick.Decimal.Tests;

/// <summary>
/// Activation infrastructure validation (D-W00): proves the pinned runtime
/// executes the test runner and the library project reference wires correctly.
/// Replaced by the real conformance matrix in D-W01 — this file documents
/// that the infrastructure itself was verified before any product code.
/// </summary>
public class ActivationInfrastructureTests
{
    [Fact]
    public void Runs_on_net10_or_later()
    {
        Assert.True(
            Environment.Version.Major >= 10,
            $"expected .NET 10+ runtime, got {Environment.Version}");
    }

    [Fact]
    public void Library_project_reference_is_wired()
    {
        var libraryAssembly = typeof(global::PrimeBrick.Decimal.ActivationAnchor).Assembly;
        Assert.Equal("PrimeBrick.Decimal", libraryAssembly.GetName().Name);
    }
}
