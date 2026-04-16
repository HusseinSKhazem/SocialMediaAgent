using ContentPilot.Application.Briefs;
using FluentAssertions;

namespace ContentPilot.Tests.Application;

public sealed class DailyBriefValidatorTests
{
    private readonly DailyBriefDtoValidator _validator = new();

    private static WeeklyOutlookDayDto[] SevenDays(DateOnly start, string verdict = "Rest") =>
        Enumerable.Range(0, 7)
            .Select(i => new WeeklyOutlookDayDto(start.AddDays(i), verdict, null, $"day {i}"))
            .ToArray();

    [Fact]
    public async Task Post_verdict_requires_content_brief()
    {
        var dto = new DailyBriefDto(
            "Post",
            new string('r', 60),
            ContentBrief: null,
            CompetitorSignals: Array.Empty<CompetitorSignalDto>(),
            WeeklyOutlook: SevenDays(DateOnly.FromDateTime(DateTime.UtcNow)));

        var result = await _validator.ValidateAsync(dto);
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName.Contains("ContentBrief"));
    }

    [Fact]
    public async Task Rest_verdict_without_content_brief_is_valid()
    {
        var dto = new DailyBriefDto(
            "Rest",
            new string('r', 60),
            ContentBrief: null,
            CompetitorSignals: Array.Empty<CompetitorSignalDto>(),
            WeeklyOutlook: SevenDays(DateOnly.FromDateTime(DateTime.UtcNow), "Rest"));

        var result = await _validator.ValidateAsync(dto);
        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public async Task Weekly_outlook_requires_exactly_seven_days()
    {
        var dto = new DailyBriefDto(
            "Rest",
            new string('r', 60),
            ContentBrief: null,
            CompetitorSignals: Array.Empty<CompetitorSignalDto>(),
            WeeklyOutlook: Array.Empty<WeeklyOutlookDayDto>());

        var result = await _validator.ValidateAsync(dto);
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == nameof(DailyBriefDto.WeeklyOutlook));
    }

    [Fact]
    public async Task Unknown_verdict_rejected()
    {
        var dto = new DailyBriefDto(
            "TurboPost",
            new string('r', 60),
            ContentBrief: null,
            CompetitorSignals: Array.Empty<CompetitorSignalDto>(),
            WeeklyOutlook: SevenDays(DateOnly.FromDateTime(DateTime.UtcNow)));

        var result = await _validator.ValidateAsync(dto);
        result.IsValid.Should().BeFalse();
    }
}
