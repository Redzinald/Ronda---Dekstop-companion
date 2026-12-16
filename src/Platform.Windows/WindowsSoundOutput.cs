using System.Runtime.Versioning;

using NAudio;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;

using Core.Interfaces;

namespace Platform.Windows;

[SupportedOSPlatform("windows")]
public class WindowsSoundOutput : ISoundOutput
{
    public void Play(byte[] wav, double volume, double pitch)
    {
        Task.Run(() => OpenDeviceAndPlay(wav, volume, pitch));
    }

    private static void OpenDeviceAndPlay(byte[] wav, double volume, double pitch)
    {
        WaveFileReader reader = new(new MemoryStream(wav));
        ISampleProvider samples = reader.ToSampleProvider();
        int sampleRate = samples.WaveFormat.SampleRate;
        ISampleProvider pitched = new WdlResamplingSampleProvider(new RelabeledSampleProvider(samples, (int)Math.Round(sampleRate * pitch)), sampleRate);

        WaveOut output = new();
        output.PlaybackStopped += (_, _) =>
        {
            output.Dispose();
            reader.Dispose();
        };

        try
        {
            output.Init(new VolumeSampleProvider(pitched) { Volume = (float)volume });
            output.Play();
        }
        catch (MmException)
        {
            output.Dispose();
            reader.Dispose();
        }
    }
}
