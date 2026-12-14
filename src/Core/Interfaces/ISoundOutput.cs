namespace Core.Interfaces;

public interface ISoundOutput
{
    void Play(byte[] wav, double volume, double pitch);
}
