using System.Text;

namespace NeuralSim.Play;

/// <summary>Agrupa texto de mesma cor para escrever menos vezes no console (menos flicker).</summary>
internal sealed class Painter
{
    private readonly StringBuilder _buffer = new();
    private ConsoleColor _fg, _bg;

    public void Put(string text, ConsoleColor fg, ConsoleColor bg)
    {
        if (_buffer.Length > 0 && (fg != _fg || bg != _bg)) Flush();
        _fg = fg;
        _bg = bg;
        _buffer.Append(text);
    }

    public void EndLine()
    {
        Flush();
        Console.ResetColor();
        Console.WriteLine();
    }

    private void Flush()
    {
        if (_buffer.Length == 0) return;
        Console.ForegroundColor = _fg;
        Console.BackgroundColor = _bg;
        Console.Write(_buffer.ToString());
        _buffer.Clear();
    }
}
