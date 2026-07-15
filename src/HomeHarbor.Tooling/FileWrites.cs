using System.Globalization;
using System.Text;

namespace HomeHarbor.Tooling;

public static class FileWrites
{
    public static async Task AtomicWriteTextAsync(
        string path,
        string contents,
        int? unixMode = null,
        CancellationToken cancellationToken = default)
    {
        var parsedMode = ParseUnixMode(unixMode);
        _ = Directory.CreateDirectory(Path.GetDirectoryName(path) ?? ".");
        var temp = path + ".tmp." + Environment.ProcessId.ToString(CultureInfo.InvariantCulture) + "." + Guid.NewGuid().ToString("N");
        await File.WriteAllTextAsync(temp, contents, new UTF8Encoding(false), cancellationToken);
        if (parsedMode is { } mode)
        {
            SetUnixMode(temp, mode);
        }

        File.Move(temp, path, overwrite: true);
    }

    public static void AtomicWriteText(string path, string contents, int? unixMode = null)
    {
        var parsedMode = ParseUnixMode(unixMode);
        _ = Directory.CreateDirectory(Path.GetDirectoryName(path) ?? ".");
        var temp = path + ".tmp." + Environment.ProcessId.ToString(CultureInfo.InvariantCulture) + "." + Guid.NewGuid().ToString("N");
        File.WriteAllText(temp, contents, new UTF8Encoding(false));
        if (parsedMode is { } mode)
        {
            SetUnixMode(temp, mode);
        }

        File.Move(temp, path, overwrite: true);
    }

    public static void EnsureDirectory(string path, int? unixMode = null)
    {
        var parsedMode = ParseUnixMode(unixMode);
        _ = Directory.CreateDirectory(path);
        if (parsedMode is { } mode)
        {
            SetUnixMode(path, mode);
        }
    }

    public static async Task CopyFileAsync(
        string source,
        string destination,
        int? unixMode = null,
        CancellationToken cancellationToken = default)
    {
        var parsedMode = ParseUnixMode(unixMode);
        _ = Directory.CreateDirectory(Path.GetDirectoryName(destination) ?? ".");
        await using var input = File.OpenRead(source);
        await using var output = File.Create(destination);
        await input.CopyToAsync(output, cancellationToken);
        if (parsedMode is { } mode)
        {
            SetUnixMode(destination, mode);
        }
    }

    private static UnixFileMode? ParseUnixMode(int? encodedMode)
    {
        if (encodedMode is not { } mode)
        {
            return null;
        }

        // Callers use chmod-style decimal digits (for example, 0640 is the
        // integer 640 in C#), not the UnixFileMode bit-field value.
        if (mode is < 0 or > 777)
        {
            throw new ArgumentOutOfRangeException(
                nameof(encodedMode),
                mode,
                "Unix mode must be encoded as chmod-style digits from 0000 through 0777.");
        }

        var user = mode / 100;
        var group = (mode / 10) % 10;
        var other = mode % 10;
        if (user > 7 || group > 7 || other > 7)
        {
            throw new ArgumentOutOfRangeException(
                nameof(encodedMode),
                mode,
                "Unix mode must contain only octal digits from 0000 through 0777.");
        }

        var parsed = (UnixFileMode)0;
        parsed |= ParseDigit(user, UnixFileMode.UserRead, UnixFileMode.UserWrite, UnixFileMode.UserExecute);
        parsed |= ParseDigit(group, UnixFileMode.GroupRead, UnixFileMode.GroupWrite, UnixFileMode.GroupExecute);
        parsed |= ParseDigit(other, UnixFileMode.OtherRead, UnixFileMode.OtherWrite, UnixFileMode.OtherExecute);
        return parsed;
    }

    private static UnixFileMode ParseDigit(
        int digit,
        UnixFileMode read,
        UnixFileMode write,
        UnixFileMode execute)
    {
        var parsed = (UnixFileMode)0;
        if ((digit & 4) != 0)
        {
            parsed |= read;
        }

        if ((digit & 2) != 0)
        {
            parsed |= write;
        }

        if ((digit & 1) != 0)
        {
            parsed |= execute;
        }

        return parsed;
    }

    private static void SetUnixMode(string path, UnixFileMode mode)
    {
        if (OperatingSystem.IsLinux() || OperatingSystem.IsMacOS())
        {
            File.SetUnixFileMode(path, mode);
        }
    }
}
