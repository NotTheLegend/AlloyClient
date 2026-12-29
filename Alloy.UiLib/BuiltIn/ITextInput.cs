using System;
using OpenTK.Platform;

namespace Alloy.UiLib.BuiltIn;

/// <summary> Gets what's typed while it has the focus </summary>
internal interface ITextInput {
    void OnManualTextInput(Key key);
    void OnTextInput(ReadOnlySpan<char> text);
}
