namespace Core.Interfaces;

public interface IIdleMonitor
{
    TimeSpan IdleFor { get; }
}
