using Core.NoGravity;

namespace Tests.NoGravity;

public static class FloatFile
{
    public static FloatClipCatalog Clips { get; } = FloatClipCatalog.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "NoGravity", "no_gravity.json")));
}
