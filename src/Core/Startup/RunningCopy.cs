namespace Core.Startup;

public sealed class RunningCopy : IDisposable
{
    public const string SecondCopySwitch = "--second-copy";

    private readonly Mutex? _mutex;

    public RunningCopy(string name, IReadOnlyList<string> args)
    {
        if (args.Contains(SecondCopySwitch))
        {
            MayStart = true;
            return;
        }

        try
        {
            _mutex = new Mutex(initiallyOwned: false, name, out bool isFirst);
            MayStart = isFirst;
            MaySave = isFirst;
        }
        catch (UnauthorizedAccessException)
        {
            MayStart = false;
        }
    }

    public bool MayStart { get; }

    public bool MaySave { get; }

    public void Dispose()
    {
        _mutex?.Dispose();
    }
}
