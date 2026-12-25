namespace Core.Interfaces;

public interface IEscapeKey
{
    /// <summary>Esc is down now, or was pressed since the last call.</summary>
    bool WasPressed();
}
