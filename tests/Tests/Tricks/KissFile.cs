using Core.Tricks;

namespace Tests.Tricks;

public static class KissFile
{
    public static KissShow Show { get; } = KissShow.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Tricks", "kiss.json")));
}
