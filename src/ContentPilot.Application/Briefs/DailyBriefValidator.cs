using FluentValidation;

namespace ContentPilot.Application.Briefs;

public sealed class DailyBriefDtoValidator : AbstractValidator<DailyBriefDto>
{
    private static readonly string[] AllowedVerdicts = ["Post", "Rest", "DoublePost", "RepostWinner"];
    private static readonly string[] AllowedPlatforms = ["Instagram", "TikTok", "YouTube", "X", "LinkedIn"];
    private static readonly string[] AllowedFormats = ["Image", "Carousel", "Reel", "Short", "LongVideo", "Thread", "Story", "Text", "Article"];

    public DailyBriefDtoValidator()
    {
        RuleFor(x => x.Verdict).Must(v => AllowedVerdicts.Contains(v))
            .WithMessage("Verdict must be Post|Rest|DoublePost|RepostWinner");
        RuleFor(x => x.VerdictReasoning).NotEmpty().MinimumLength(40).MaximumLength(600);
        RuleFor(x => x.WeeklyOutlook).NotNull().Must(o => o.Count == 7)
            .WithMessage("WeeklyOutlook must have exactly 7 days");
        RuleForEach(x => x.WeeklyOutlook).ChildRules(d =>
        {
            d.RuleFor(x => x.Headline).NotEmpty().MaximumLength(160);
            d.RuleFor(x => x.Verdict).Must(v => AllowedVerdicts.Contains(v));
            d.RuleFor(x => x.Platform).Must(p => p is null || AllowedPlatforms.Contains(p));
        });
        RuleFor(x => x.CompetitorSignals).NotNull();
        RuleForEach(x => x.CompetitorSignals).ChildRules(s =>
        {
            s.RuleFor(x => x.Platform).Must(p => AllowedPlatforms.Contains(p));
            s.RuleFor(x => x.Handle).NotEmpty().MaximumLength(80);
            s.RuleFor(x => x.Summary).NotEmpty().MaximumLength(400);
            s.RuleFor(x => x.WhyItWorks).NotEmpty().MaximumLength(400);
        });

        When(x => x.ContentBrief is not null, () =>
        {
            RuleFor(x => x.ContentBrief!).ChildRules(c =>
            {
                c.RuleFor(x => x.Platform).Must(p => AllowedPlatforms.Contains(p));
                c.RuleFor(x => x.Format).Must(f => AllowedFormats.Contains(f));
                c.RuleFor(x => x.Hook).NotEmpty().MaximumLength(280);
                c.RuleFor(x => x.Caption).NotEmpty().MaximumLength(2200);
                c.RuleFor(x => x.Hashtags).NotNull().Must(h => h.Count <= 30);
                c.RuleFor(x => x.ThumbnailDirection).NotEmpty().MaximumLength(400);
                c.RuleFor(x => x.Reasoning).NotEmpty().MaximumLength(600);
            });
        });

        When(x => x.Verdict is "Post" or "DoublePost" or "RepostWinner", () =>
        {
            RuleFor(x => x.ContentBrief).NotNull()
                .WithMessage("ContentBrief is required when verdict implies posting.");
        });
    }
}
