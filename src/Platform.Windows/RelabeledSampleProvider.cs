using NAudio.Wave;

namespace Platform.Windows;

internal sealed class RelabeledSampleProvider(ISampleProvider source, int sampleRate) : ISampleProvider
{
    public WaveFormat WaveFormat { get; } = WaveFormat.CreateIeeeFloatWaveFormat(sampleRate, source.WaveFormat.Channels);

    public int Read(Span<float> buffer)
    {
        return source.Read(buffer);
    }
}
