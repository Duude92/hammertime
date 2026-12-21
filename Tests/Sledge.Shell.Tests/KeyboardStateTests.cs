using Sledge.Shell.Input;

namespace Sledge.Shell.Tests;

public class KeyboardStateTests : IDisposable
{
    private sealed class FakeKeyboardProvider : IKeyboardStateProvider
    {
        public bool Ctrl { get; set; }
        public bool Shift { get; set; }
        public bool Alt { get; set; }
        public bool CapsLocked { get; set; }
        public bool ScrollLocked { get; set; }
        public bool NumLocked { get; set; }
        public EditorKeyModifiers CurrentModifiers { get; set; }
        public EditorMouseButtons MouseButtons { get; set; }
        public HashSet<EditorKeys> DownKeys { get; } = new();
        public HashSet<EditorKeys> ToggledKeys { get; } = new();
        public bool IsKeyDown(EditorKeys key) => DownKeys.Contains(key);
        public bool IsKeyToggled(EditorKeys key) => ToggledKeys.Contains(key);
    }

    public void Dispose()
    {
        KeyboardState.Provider = null!;
    }

    [Fact]
    public void NullProvider_FallsBackToEmptyProvider()
    {
        KeyboardState.Provider = null!;

        Assert.False(KeyboardState.Ctrl);
        Assert.False(KeyboardState.Shift);
        Assert.False(KeyboardState.Alt);
        Assert.Equal(EditorKeyModifiers.None, KeyboardState.CurrentModifiers);
        Assert.Equal(EditorMouseButtons.None, KeyboardState.MouseButtons);
        Assert.False(KeyboardState.IsKeyDown(EditorKeys.A));
        Assert.False(KeyboardState.IsKeyToggled(EditorKeys.CapsLock));
    }

    [Fact]
    public void CustomProvider_ForwardsStateAndIsAnyKeyDown()
    {
        var fake = new FakeKeyboardProvider
        {
            Ctrl = true,
            Shift = true,
            CurrentModifiers = EditorKeyModifiers.Control | EditorKeyModifiers.Shift,
            MouseButtons = EditorMouseButtons.Left
        };
        fake.DownKeys.Add(EditorKeys.Space);
        fake.ToggledKeys.Add(EditorKeys.NumLock);

        KeyboardState.Provider = fake;

        Assert.True(KeyboardState.Ctrl);
        Assert.True(KeyboardState.Shift);
        Assert.False(KeyboardState.Alt);
        Assert.Equal(EditorMouseButtons.Left, KeyboardState.MouseButtons);
        Assert.True(KeyboardState.IsKeyDown(EditorKeys.Space));
        Assert.True(KeyboardState.IsAnyKeyDown(EditorKeys.A, EditorKeys.Space));
        Assert.False(KeyboardState.IsAnyKeyDown(EditorKeys.A, EditorKeys.B));
        Assert.True(KeyboardState.IsKeyToggled(EditorKeys.NumLock));
    }

    [Theory]
    [InlineData(EditorKeys.None, EditorKeyModifiers.None, "")]
    [InlineData(EditorKeys.A, EditorKeyModifiers.None, "A")]
    [InlineData(EditorKeys.S, EditorKeyModifiers.Control, "Ctrl+S")]
    [InlineData(EditorKeys.Enter, EditorKeyModifiers.Control | EditorKeyModifiers.Alt | EditorKeyModifiers.Shift, "Ctrl+Alt+Shift+Enter")]
    [InlineData(EditorKeys.Delete, EditorKeyModifiers.Shift, "Shift+Del")]
    [InlineData(EditorKeys.Back, EditorKeyModifiers.None, "Backspace")]
    [InlineData(EditorKeys.D5, EditorKeyModifiers.Alt, "Alt+5")]
    public void KeysToString_FormatsModifiersAndMappedKeyNames(EditorKeys key, EditorKeyModifiers mods, string expected)
    {
        Assert.Equal(expected, KeyboardState.KeysToString(key, mods));
    }
}
