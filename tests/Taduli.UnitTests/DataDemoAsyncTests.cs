using System.Reflection;
using System.Runtime.CompilerServices;
using Taduli.UI.Features.DemoData.Pages;

namespace Taduli.UnitTests;

public sealed class DataDemoAsyncTests
{
    [Fact]
    public void OnInitializedAsyncUsesStandardAsyncStateMachineForWebAssembly()
    {
        var method = typeof(DataDemo).GetMethod(
            "OnInitializedAsync",
            BindingFlags.Instance | BindingFlags.NonPublic);

        method.ShouldNotBeNull()
            .GetCustomAttribute<AsyncStateMachineAttribute>()
            .ShouldNotBeNull();
    }
}
