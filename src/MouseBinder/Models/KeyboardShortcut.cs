using System.ComponentModel;

namespace MouseBinder.Models;

internal sealed class KeyboardShortcut
{
    private static readonly IReadOnlyDictionary<ushort, string> FriendlyNames =
        new Dictionary<ushort, string>
        {
            [NativeMethods.VK_LCONTROL] = "Left Ctrl",
            [NativeMethods.VK_RCONTROL] = "Right Ctrl",
            [NativeMethods.VK_LSHIFT] = "Left Shift",
            [NativeMethods.VK_RSHIFT] = "Right Shift",
            [NativeMethods.VK_LMENU] = "Left Alt",
            [NativeMethods.VK_RMENU] = "Right Alt",
            [NativeMethods.VK_LWIN] = "Left Win",
            [NativeMethods.VK_RWIN] = "Right Win",
            [(ushort)Keys.Space] = "Space",
            [(ushort)Keys.Return] = "Enter",
            [(ushort)Keys.Escape] = "Esc",
            [(ushort)Keys.Back] = "Backspace",
            [(ushort)Keys.Prior] = "Page Up",
            [(ushort)Keys.Next] = "Page Down",
            [(ushort)Keys.Capital] = "Caps Lock",
            [(ushort)Keys.BrowserBack] = "Browser Back",
            [(ushort)Keys.BrowserForward] = "Browser Forward"
        };

    public static KeyboardShortcut DefaultTarget =>
        new([NativeMethods.VK_LSHIFT, (ushort)Keys.F13]);

    public KeyboardShortcut()
    {
    }

    public KeyboardShortcut(IEnumerable<ushort> virtualKeys)
    {
        VirtualKeys = virtualKeys.Distinct().Take(3).ToList();
    }

    public List<ushort> VirtualKeys { get; set; } = [];

    public bool IsEmpty => VirtualKeys.Count == 0;

    public KeyboardShortcut Copy() => new(VirtualKeys);

    public override string ToString()
    {
        if (IsEmpty)
        {
            return "None — block the source only";
        }

        return string.Join(" + ", VirtualKeys.Select(GetFriendlyName));
    }

    public static string GetFriendlyName(ushort virtualKey)
    {
        if (FriendlyNames.TryGetValue(virtualKey, out var name))
        {
            return name;
        }

        try
        {
            var converted = new KeysConverter().ConvertToString((Keys)virtualKey);
            return string.IsNullOrWhiteSpace(converted)
                ? $"Key 0x{virtualKey:X2}"
                : converted;
        }
        catch (NotSupportedException)
        {
            return $"Key 0x{virtualKey:X2}";
        }
    }
}
