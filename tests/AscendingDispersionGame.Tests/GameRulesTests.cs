using System.ComponentModel.DataAnnotations;
using ascending_dispersion_game.Models;
using ascending_dispersion_game.Services.Game;
using ascending_dispersion_game.ViewModels.Game;

namespace AscendingDispersionGame.Tests;

public class GameRulesTests
{
    private static readonly int[] Puzzle = [17, 3, 25, 8];

    [Theory]
    [InlineData(3, 10, 30)]
    [InlineData(10, 999, 120)]
    [InlineData(10, 10, 60)]
    [InlineData(3, 999, 60)]
    public void Settings_AcceptBoundaries(int count, int max, int duration)
    {
        var settings = new GameSettings(count, max, duration);
        var input = new GameSettingsInputModel { NumberCount = count, MaxNumber = max, DurationSeconds = duration };

        Assert.Equal(count, settings.NumberCount);
        Assert.Equal(max, settings.MaxNumber);
        Assert.Equal(duration, settings.DurationSeconds);
        Assert.Empty(Validate(input));
        Assert.Equal(settings, input.ToSettings());
    }

    [Theory]
    [InlineData(2, 25, 60)]
    [InlineData(11, 25, 60)]
    [InlineData(5, 9, 60)]
    [InlineData(5, 1000, 60)]
    [InlineData(5, 25, 0)]
    [InlineData(5, 25, 45)]
    [InlineData(5, 25, 180)]
    public void Settings_RejectOutOfRange(int count, int max, int duration)
    {
        var input = new GameSettingsInputModel { NumberCount = count, MaxNumber = max, DurationSeconds = duration };

        Assert.Throws<ArgumentOutOfRangeException>(() => new GameSettings(count, max, duration));
        Assert.Single(Validate(input));
    }

    [Fact]
    public void SettingsForm_DefaultsToFiveNumbersUpTo25For60Seconds()
    {
        var input = new GameSettingsInputModel();

        Assert.Equal(new GameSettings(5, 25, 60), input.ToSettings());
    }

    [Theory]
    [InlineData(3, 10)]
    [InlineData(10, 10)]
    [InlineData(10, 999)]
    [InlineData(3, 999)]
    public void Generator_ReturnsUniqueUnsortedNumbersInRange(int count, int max)
    {
        var settings = new GameSettings(count, max, 60);
        var generator = new PuzzleGenerator(new Random(count * 1000 + max));

        for (var i = 0; i < 200; i++)
        {
            var numbers = generator.Generate(settings);

            Assert.Equal(count, numbers.Length);
            Assert.Equal(count, numbers.Distinct().Count());
            Assert.All(numbers, n => Assert.InRange(n, 1, max));
            Assert.NotEqual(numbers.Order(), numbers);
        }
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

    private static List<ValidationResult> Validate(object model)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(model, new ValidationContext(model), results, validateAllProperties: true);
        return results;
    }
}
