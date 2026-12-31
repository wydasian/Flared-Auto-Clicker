namespace Flared;

public sealed record CommunityTiming(string Name, Timing Values)
{
    public static IReadOnlyList<CommunityTiming> All { get; } = Array.AsReadOnly<CommunityTiming>(
    [
        new("Godlike MS", new(22.37, .46)),
        new("Crit V8 MS", new(82.91, 83.52)),
        new("YoLocal MS", new(24.89, 10.81)),
        new("Snoopys MS", new(40.03, 29.86)),
        new("Asian MS", new(134, 81.55)),
        new("Bacon MS", new(105, 30)),
        new("Ish MS", new(131.68, 81.37)),
        new("Chubby Waffles MS", new(69.41, 67.61))
    ]);

    public void Load(Profile profile)
    {
        Values.Validate();
        if (profile.Output == "Right")
            profile.Right = Values;
        else
            profile.Left = Values;
    }
}
