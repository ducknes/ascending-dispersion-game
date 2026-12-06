using System.ComponentModel.DataAnnotations;
using ascending_dispersion_game.Models;
using ascending_dispersion_game.Services.Game;
using ascending_dispersion_game.ViewModels.Game;

namespace AscendingDispersionGame.Tests;

public class GameRulesTests
{
    private static readonly int[] Puzzle = [17, 3, 25, 8];

    [Theory]
    [InlineData(3, -999, -997, 15, 0, 0)]
    [InlineData(15, 985, 999, 180, 10, 5)]
    [InlineData(15, -999, 999, 45, 7, 3)]
    [InlineData(3, 1, 3, 90, 2, 1)]
    public void Settings_AcceptBoundaries(int count, int min, int max, int duration, int penalty, int bonus)
    {
        var settings = GameSettings.Custom(count, min, max, duration, penalty, bonus, closeNumbers: true);
        var input = CustomInput(count, min, max, duration, penalty, bonus, closeNumbers: true);

        Assert.Equal(
            (DifficultyLevel.Custom, count, min, max, duration, penalty, bonus, true),
            (settings.Level, settings.NumberCount, settings.MinNumber, settings.MaxNumber,
                settings.DurationSeconds, settings.PenaltySeconds, settings.BonusSeconds, settings.CloseNumbers));
        Assert.Empty(Validate(input));
        Assert.Equal(settings, input.ToSettings());
    }

    [Theory]
    [InlineData(2, 1, 25, 60, 5, 0)]
    [InlineData(16, 1, 25, 60, 5, 0)]
    [InlineData(5, -1000, 25, 60, 5, 0)]
    [InlineData(5, 1, 1000, 60, 5, 0)]
    [InlineData(5, 10, 10, 60, 5, 0)]
    [InlineData(5, 10, 9, 60, 5, 0)]
    [InlineData(5, 1, 4, 60, 5, 0)]
    [InlineData(5, 1, 25, 0, 5, 0)]
    [InlineData(5, 1, 25, 100, 5, 0)]
    [InlineData(5, 1, 25, 60, 3, 0)]
    [InlineData(5, 1, 25, 60, 5, 4)]
    public void Settings_RejectOutOfRange(int count, int min, int max, int duration, int penalty, int bonus)
    {
        var input = CustomInput(count, min, max, duration, penalty, bonus);

        Assert.Throws<ArgumentOutOfRangeException>(
            () => GameSettings.Custom(count, min, max, duration, penalty, bonus, closeNumbers: false));
        Assert.Single(Validate(input));
    }

    [Theory]
    [InlineData(DifficultyLevel.Easy, 4, 1, 20, 120, 2, 0, false)]
    [InlineData(DifficultyLevel.Medium, 6, 1, 50, 90, 5, 2, false)]
    [InlineData(DifficultyLevel.Hard, 9, -50, 100, 60, 7, 3, false)]
    [InlineData(DifficultyLevel.Expert, 12, -999, 999, 45, 10, 3, true)]
    public void ForLevel_MatchesPresetTable(
        DifficultyLevel level, int count, int min, int max, int duration, int penalty, int bonus, bool close)
    {
        var settings = GameSettings.ForLevel(level);
        var input = new GameSettingsInputModel { Level = level };

        Assert.Equal(
            (level, count, min, max, duration, penalty, bonus, close),
            (settings.Level, settings.NumberCount, settings.MinNumber, settings.MaxNumber,
                settings.DurationSeconds, settings.PenaltySeconds, settings.BonusSeconds, settings.CloseNumbers));
        Assert.Empty(Validate(input));
        Assert.Equal(settings, input.ToSettings());
    }

    [Fact]
    public void ForLevel_RejectsCustom()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => GameSettings.ForLevel(DifficultyLevel.Custom));
    }

    [Theory]
    [InlineData(DifficultyLevel.Custom)]
    [InlineData((DifficultyLevel)99)]
    public void SettingsForm_RejectsCustomWithoutFieldsAndUnknownLevel(DifficultyLevel level)
    {
        Assert.Single(Validate(new GameSettingsInputModel { Level = level }));
    }

    [Fact]
    public void SettingsForm_DefaultsToEasy()
    {
        var input = new GameSettingsInputModel();

        Assert.Equal(GameSettings.ForLevel(DifficultyLevel.Easy), input.ToSettings());
        Assert.Equal(GameSettings.Default, input.ToSettings());
    }

    [Theory]
    [InlineData(3, 1, 10, false)]
    [InlineData(10, 1, 10, false)]
    [InlineData(10, 1, 999, false)]
    [InlineData(3, -999, 999, false)]
    [InlineData(15, -999, -985, false)]
    [InlineData(3, -999, 999, true)]
    [InlineData(15, -999, 999, true)]
    [InlineData(10, -5, 4, true)]
    [InlineData(12, -20, 3, true)]
    public void Generator_ReturnsUniqueUnsortedNumbersInRange(int count, int min, int max, bool close)
    {
        var settings = GameSettings.Custom(count, min, max, 60, 0, 0, close);
        var generator = new PuzzleGenerator(new Random(count * 10000 + max - min));

        for (var i = 0; i < 200; i++)
        {
            var numbers = generator.Generate(settings);

            Assert.Equal(count, numbers.Length);
            Assert.Equal(count, numbers.Distinct().Count());
            Assert.All(numbers, n => Assert.InRange(n, min, max));
            Assert.NotEqual(numbers.Order(), numbers);
            if (close)
            {
                Assert.True(numbers.Max() - numbers.Min() < 2 * count);
            }
        }
    }

    [Fact]
    public void Generator_CloseNumbers_ReachBothRangeEnds()
    {
        var settings = GameSettings.Custom(3, -10, 10, 60, 0, 0, closeNumbers: true);
        var generator = new PuzzleGenerator(new Random(42));

        var all = Enumerable.Range(0, 500).SelectMany(_ => generator.Generate(settings)).ToHashSet();

        Assert.Contains(-10, all);
        Assert.Contains(10, all);
    }

    [Theory]
    [InlineData(new[] { 3, 8, 17, 25 }, AnswerCheck.Correct)]
    [InlineData(new[] { 3, 17, 8, 25 }, AnswerCheck.WrongOrder)]
    [InlineData(new[] { 25, 17, 8, 3 }, AnswerCheck.WrongOrder)]
    [InlineData(new[] { 3, 8, 17 }, AnswerCheck.InvalidComposition)]
    [InlineData(new int[0], AnswerCheck.InvalidComposition)]
    [InlineData(new[] { 3, 8, 8, 25 }, AnswerCheck.InvalidComposition)]
    [InlineData(new[] { 3, 8, 17, 24 }, AnswerCheck.InvalidComposition)]
    [InlineData(new[] { 1, 3, 8, 17, 25 }, AnswerCheck.InvalidComposition)]
    public void Check_DistinguishesOrderFromComposition(int[] arrangement, AnswerCheck want)
    {
        Assert.Equal(want, GameRules.Check(Puzzle, arrangement));
    }

    [Fact]
    public void Check_TreatsMissingArrangementAsInvalidComposition()
    {
        Assert.Equal(AnswerCheck.InvalidComposition, GameRules.Check(Puzzle, null));
    }

    [Theory]
    [InlineData(DifficultyLevel.Easy, 4, 1)]
    [InlineData(DifficultyLevel.Medium, 12, 2)]
    [InlineData(DifficultyLevel.Hard, 27, 3)]
    [InlineData(DifficultyLevel.Expert, 60, 5)]
    public void Score_UsesLevelMultiplier(DifficultyLevel level, int wantPoints, int wantMistakeCost)
    {
        var settings = GameSettings.ForLevel(level);

        Assert.Equal(wantPoints, GameRules.PointsForCorrect(settings));
        Assert.Equal(100 - wantMistakeCost, GameRules.ApplyMistake(100, settings));
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(4, 0)]
    [InlineData(5, 0)]
    [InlineData(6, 1)]
    public void ApplyMistake_DoesNotGoBelowZero(int score, int want)
    {
        Assert.Equal(want, GameRules.ApplyMistake(score, GameSettings.ForLevel(DifficultyLevel.Expert)));
    }

    [Fact]
    public void Score_CustomUsesMultiplierOne()
    {
        var settings = GameSettings.Custom(7, 1, 50, 60, 0, 0, closeNumbers: false);

        Assert.Equal(7, GameRules.PointsForCorrect(settings));
        Assert.Equal(9, GameRules.ApplyMistake(10, settings));
    }

    [Theory]
    [InlineData(30, 32)]
    [InlineData(89, 90)]
    [InlineData(90, 90)]
    public void ApplyBonus_CapsAtLevelDuration(int secondsLeft, int wantSecondsLeft)
    {
        var settings = GameSettings.ForLevel(DifficultyLevel.Medium);
        var now = new DateTimeOffset(2026, 12, 6, 12, 0, 0, TimeSpan.Zero);

        var deadline = GameRules.ApplyBonus(now.AddSeconds(secondsLeft), now, settings);

        Assert.Equal(now.AddSeconds(wantSecondsLeft), deadline);
    }

    [Fact]
    public void ApplyPenalty_SubtractsLevelPenalty()
    {
        var deadline = new DateTimeOffset(2026, 12, 6, 12, 0, 0, TimeSpan.Zero);

        Assert.Equal(deadline.AddSeconds(-7), GameRules.ApplyPenalty(deadline, GameSettings.ForLevel(DifficultyLevel.Hard)));
    }

    private static GameSettingsInputModel CustomInput(
        int count, int min, int max, int duration, int penalty, int bonus, bool closeNumbers = false) => new()
    {
        Level = DifficultyLevel.Custom,
        Custom = new CustomSettingsInputModel
        {
            NumberCount = count,
            MinNumber = min,
            MaxNumber = max,
            DurationSeconds = duration,
            PenaltySeconds = penalty,
            BonusSeconds = bonus,
            CloseNumbers = closeNumbers,
        },
    };

    /// <summary>Как MVC: сначала атрибуты вложенной модели, затем проверки формы, если атрибуты прошли.</summary>
    private static List<ValidationResult> Validate(GameSettingsInputModel model)
    {
        var results = new List<ValidationResult>();
        if (model.Custom is { } custom)
        {
            Validator.TryValidateObject(custom, new ValidationContext(custom), results, validateAllProperties: true);
        }

        if (results.Count == 0)
        {
            Validator.TryValidateObject(model, new ValidationContext(model), results, validateAllProperties: true);
        }

        return results;
    }
}
