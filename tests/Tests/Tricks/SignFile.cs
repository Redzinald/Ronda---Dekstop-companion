using Core.Tricks;

namespace Tests.Tricks;

public static class SignFile
{
    public static SignShow Show { get; } = SignShow.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Tricks", "trick_sign.json")));
}
