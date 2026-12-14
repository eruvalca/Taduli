using Microsoft.AspNetCore.Components;

namespace Taduli.UI.Features.Home.Components;

public sealed partial class FirstRunTaskPrompt
{
    private ElementReference _headingElement;

    public ValueTask FocusAsync() => _headingElement.FocusAsync();
}
