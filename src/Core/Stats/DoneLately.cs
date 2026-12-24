using Core.Tricks;

namespace Core.Stats;

public record DoneLately(Care Care, Trick? Trick, int Times, DateTimeOffset LastAt);
