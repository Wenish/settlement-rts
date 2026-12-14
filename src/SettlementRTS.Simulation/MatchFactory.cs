namespace SettlementRTS.Simulation;

public static class MatchFactory
{
    public static GameSimulation CreateHumanVsHuman(int seed = 12345, int width = 64, int height = 64) =>
        Create(CreateTwoPlayerConfiguration(MatchMode.HumanVsHuman, seed, width, height, true, true));

    public static GameSimulation CreateHumanVsAi(int seed = 12345, int width = 64, int height = 64) =>
        Create(CreateTwoPlayerConfiguration(MatchMode.HumanVsAi, seed, width, height, true, false));

    public static GameSimulation CreateAiVsAi(int seed = 12345, int width = 64, int height = 64) =>
        Create(CreateTwoPlayerConfiguration(MatchMode.AiVsAi, seed, width, height, false, false));

    public static GameSimulation Create(MatchConfiguration configuration)
    {
        Validate(configuration);
        var stableConfiguration = configuration with
        {
            Players = Array.AsReadOnly(configuration.Players.OrderBy(player => player.Id).ToArray()),
        };
        var simulation = new GameSimulation(stableConfiguration.Width, stableConfiguration.Height,
            stableConfiguration.Seed);
        simulation.InitializeMatch(stableConfiguration);
        return simulation;
    }

    internal static void Validate(MatchConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        if (configuration.Width < 32 || configuration.Height < 32 || configuration.AiDecisionIntervalTicks <= 0 ||
            configuration.Players is null || configuration.Players.Count < 2)
            throw new ArgumentException("Match configuration must define a playable map and at least two players.",
                nameof(configuration));
        if (configuration.Players.Select(player => player.Id).Distinct().Count() != configuration.Players.Count ||
            configuration.Players.Select(player => player.TeamId).Distinct().Count() < 2 ||
            configuration.Players.Any(player => player.Id <= 0 || string.IsNullOrWhiteSpace(player.Name) ||
                !double.IsFinite(player.StartingPosition.X) || !double.IsFinite(player.StartingPosition.Y) ||
                player.StartingPosition.X < 0 || player.StartingPosition.Y < 0 ||
                player.StartingPosition.X + 4 > configuration.Width ||
                player.StartingPosition.Y + 4 > configuration.Height))
            throw new ArgumentException("Match player slots or starting positions are invalid.", nameof(configuration));
        var humanCount = configuration.Players.Count(player => player.IsHuman);
        if (configuration.Type switch
            {
                MatchMode.HumanVsHuman => humanCount != 2,
                MatchMode.HumanVsAi => humanCount != 1,
                MatchMode.AiVsAi => humanCount != 0,
                _ => true,
            })
            throw new ArgumentException("Match type does not match the configured player slots.", nameof(configuration));
    }

    private static MatchConfiguration CreateTwoPlayerConfiguration(
        MatchMode type, int seed, int width, int height, bool firstHuman, bool secondHuman)
    {
        var positions = new[]
        {
            new Vec2(4, 4),
            new Vec2(width - 8, height - 8),
        };
        return new MatchConfiguration(width, height, seed, type,
        [
            new MatchPlayerSetup(1, firstHuman ? "Player 1" : "AI 1", firstHuman, 1, positions[0]),
            new MatchPlayerSetup(2, secondHuman ? "Player 2" : "AI 2", secondHuman, 2, positions[1]),
        ]);
    }
}
