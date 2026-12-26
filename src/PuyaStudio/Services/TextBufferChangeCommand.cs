using Bluent.Core;

namespace Bluent.PuyaStudio.Services;

internal sealed class TextBufferChangeCommand : ICommand
{
    private readonly string _previousValue;
    private readonly string _nextValue;
    private readonly Action<string> _apply;

    public TextBufferChangeCommand(string previousValue, string nextValue, Action<string> apply)
    {
        _previousValue = previousValue;
        _nextValue = nextValue;
        _apply = apply;
    }

    public void Do() => _apply(_nextValue);

    public void Undo() => _apply(_previousValue);
}