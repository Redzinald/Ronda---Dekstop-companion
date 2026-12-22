namespace Core.Interfaces;

public interface IAlwaysOnTop
{
    void KeepOnTop(IReadOnlyList<nint> bottomToTop);
}
