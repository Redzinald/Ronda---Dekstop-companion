using Core.Menu;

namespace Core.Tricks;

public record SignLook(IReadOnlyList<SignDraw> Draws, IReadOnlyList<SignClod> Clods, DayOrNight Time);
