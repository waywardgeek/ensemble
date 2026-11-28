using System.Text;

namespace Ensemble;

public sealed partial class Job
{
    // Line editing within each fresh observation, not a screen emulator.
    // Negative actions: -1 ignored, -2/-3/-4 erase line modes 0/1/2.
    // UTF-8 continuation bytes are ordinary bytes here, never C1 controls.
    private static partial int PlainTerminalByte(byte value, ref TerminalReportState state, ref int eraseMode)
    {
        switch (state)
        {
            case TerminalReportState.ControlString:
                if (value == 7) state = TerminalReportState.Text;
                else if (value == 27) state = TerminalReportState.StringEscape;
                return -1;
            case TerminalReportState.StringEscape:
                state = value is 92 or 7 ? TerminalReportState.Text
                    : value == 27 ? TerminalReportState.StringEscape : TerminalReportState.ControlString;
                return -1;
        }
        if (value == 27)
        {
            state = TerminalReportState.Escape;
            return -1;
        }
        switch (state)
        {
            case TerminalReportState.Escape:
                eraseMode = 0;
                state = value switch
                {
                    (byte)'[' => TerminalReportState.Csi,
                    (byte)']' or (byte)'P' or (byte)'^' or (byte)'_' => TerminalReportState.ControlString,
                    >= 0x20 and <= 0x2f => TerminalReportState.Intermediate,
                    _ => TerminalReportState.Text
                };
                return -1;
            case TerminalReportState.Intermediate:
                if (value is < 0x20 or > 0x2f) state = TerminalReportState.Text;
                return -1;
            case TerminalReportState.Csi:
                if (value is >= 0x40 and <= 0x7e)
                {
                    state = TerminalReportState.Text;
                    return value == (byte)'K' && eraseMode >= 0 ? -2 - eraseMode : -1;
                }
                if (value is 10 or 13)
                {
                    // A malformed CSI must not consume subsequent log lines.
                    state = TerminalReportState.Text;
                    return value;
                }
                // Only the default or one mode digit is supported. Other CSI
                // parameters remain inert, including private/compound modes.
                eraseMode = eraseMode == 0 && value is >= (byte)'0' and <= (byte)'2'
                    ? value - (byte)'0' : -1;
                return -1;
            default:
                if (value == 13) return 13;
                return value is 9 or 10 || value >= 32 && value != 127 ? value : -1;
        }
    }

    private partial byte[] PlainCommandReport(ReadOnlySpan<byte> source)
    {
        var output = new StringBuilder();
        var line = new List<Rune>();
        int column = 0;
        using var printable = new MemoryStream();
        void FlushPrintable()
        {
            foreach (Rune character in Encoding.UTF8.GetString(printable.GetBuffer(), 0, (int)printable.Length).EnumerateRunes())
            {
                while (line.Count <= column) line.Add(new Rune(' '));
                line[column++] = character;
            }
            printable.SetLength(0);
        }
        void CommitLine()
        {
            foreach (Rune character in line) output.Append(character.ToString());
            line.Clear();
            column = 0;
        }
        foreach (byte value in source)
        {
            int action = PlainTerminalByte(value, ref terminalReportState, ref terminalEraseMode);
            if (action == -1) continue;
            if (action >= 0 && action is not (10 or 13))
            {
                printable.WriteByte((byte)action);
                continue;
            }
            FlushPrintable();
            switch (action)
            {
                case 13: column = 0; break;
                case 10: CommitLine(); output.Append('\n'); break;
                case -2:
                    if (column < line.Count) line.RemoveRange(column, line.Count - column);
                    break;
                case -3:
                    while (line.Count <= column) line.Add(new Rune(' '));
                    for (int n = 0; n <= column; n++) line[n] = new Rune(' ');
                    break;
                case -4: line.Clear(); break;
            }
        }
        FlushPrintable();
        CommitLine();
        return Encoding.UTF8.GetBytes(output.ToString());
    }

    // Called under gate and the observation semaphore, before send_input moves
    // the raw cursor. Skipping a prompt must not lose an unfinished escape prefix.
    private partial void SkipCommandReportBytes()
    {
        if (!commandJob || cursor == bytes) return;
        using var reader = Parent().Parent().Sandbox().OpenFile(OutputPath, FileMode.Open, FileAccess.Read);
        reader.Position = cursor;
        Span<byte> buffer = stackalloc byte[4096];
        long remaining = bytes - cursor;
        while (remaining > 0)
        {
            int count = reader.Read(buffer[..(int)Math.Min(buffer.Length, remaining)]);
            if (count == 0) break;
            foreach (byte value in buffer[..count]) PlainTerminalByte(value, ref terminalReportState, ref terminalEraseMode);
            remaining -= count;
        }
    }
}
