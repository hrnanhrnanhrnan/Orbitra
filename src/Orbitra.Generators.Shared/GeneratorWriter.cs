using System.Text;

namespace Orbitra.Generators.Shared;

internal sealed class GeneratorWriter
{
    private int _indentation;
    private readonly StringBuilder _sb = new();

    public void Append(string line = "")
    {
        if (line.Length > 0)
        {
            _sb.Append(new string(' ', _indentation * 4));
        }

        _sb.AppendLine(line);
    }

    public void Indent()
        => _indentation++;

    public void Outdent()
        => _indentation--;

    public void ResetIndentation()
        => _indentation = 0;

    public override string ToString()
    {
        return _sb.ToString();
    }
}
