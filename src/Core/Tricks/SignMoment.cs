using Core.Menu;

namespace Core.Tricks;

public record SignMoment(Trick Trick, bool IsLearned, DayOrNight Time, int Left, bool IsCalm, int Frame);
