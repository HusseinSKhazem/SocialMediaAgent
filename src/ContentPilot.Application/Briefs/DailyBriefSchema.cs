using System.Text.Json.Nodes;

namespace ContentPilot.Application.Briefs;

internal static class DailyBriefSchema
{
    public static JsonObject Build() => new()
    {
        ["type"] = "object",
        ["additionalProperties"] = false,
        ["required"] = new JsonArray("verdict", "verdict_reasoning", "competitor_signals", "weekly_outlook"),
        ["properties"] = new JsonObject
        {
            ["verdict"] = new JsonObject
            {
                ["type"] = "string",
                ["enum"] = new JsonArray("Post", "Rest", "DoublePost", "RepostWinner")
            },
            ["verdict_reasoning"] = new JsonObject
            {
                ["type"] = "string",
                ["minLength"] = 40,
                ["maxLength"] = 600
            },
            ["content_brief"] = new JsonObject
            {
                ["type"] = new JsonArray("object", "null"),
                ["additionalProperties"] = false,
                ["required"] = new JsonArray("platform", "format", "hook", "caption", "hashtags", "suggested_post_at_utc", "thumbnail_direction", "reasoning"),
                ["properties"] = new JsonObject
                {
                    ["platform"] = new JsonObject
                    {
                        ["type"] = "string",
                        ["enum"] = new JsonArray("Instagram", "TikTok", "YouTube", "X", "LinkedIn")
                    },
                    ["format"] = new JsonObject
                    {
                        ["type"] = "string",
                        ["enum"] = new JsonArray("Image", "Carousel", "Reel", "Short", "LongVideo", "Thread", "Story", "Text", "Article")
                    },
                    ["hook"] = new JsonObject { ["type"] = "string", ["minLength"] = 4, ["maxLength"] = 280 },
                    ["caption"] = new JsonObject { ["type"] = "string", ["minLength"] = 10, ["maxLength"] = 2200 },
                    ["hashtags"] = new JsonObject
                    {
                        ["type"] = "array",
                        ["maxItems"] = 30,
                        ["items"] = new JsonObject { ["type"] = "string", ["minLength"] = 1, ["maxLength"] = 100 }
                    },
                    ["suggested_post_at_utc"] = new JsonObject { ["type"] = "string", ["format"] = "date-time" },
                    ["thumbnail_direction"] = new JsonObject { ["type"] = "string", ["minLength"] = 4, ["maxLength"] = 400 },
                    ["reasoning"] = new JsonObject { ["type"] = "string", ["minLength"] = 20, ["maxLength"] = 600 }
                }
            },
            ["competitor_signals"] = new JsonObject
            {
                ["type"] = "array",
                ["minItems"] = 0,
                ["maxItems"] = 5,
                ["items"] = new JsonObject
                {
                    ["type"] = "object",
                    ["additionalProperties"] = false,
                    ["required"] = new JsonArray("platform", "handle", "summary", "why_it_works"),
                    ["properties"] = new JsonObject
                    {
                        ["platform"] = new JsonObject
                        {
                            ["type"] = "string",
                            ["enum"] = new JsonArray("Instagram", "TikTok", "YouTube", "X", "LinkedIn")
                        },
                        ["handle"] = new JsonObject { ["type"] = "string", ["minLength"] = 1, ["maxLength"] = 80 },
                        ["summary"] = new JsonObject { ["type"] = "string", ["minLength"] = 10, ["maxLength"] = 400 },
                        ["why_it_works"] = new JsonObject { ["type"] = "string", ["minLength"] = 10, ["maxLength"] = 400 },
                        ["permalink_url"] = new JsonObject { ["type"] = new JsonArray("string", "null") }
                    }
                }
            },
            ["weekly_outlook"] = new JsonObject
            {
                ["type"] = "array",
                ["minItems"] = 7,
                ["maxItems"] = 7,
                ["items"] = new JsonObject
                {
                    ["type"] = "object",
                    ["additionalProperties"] = false,
                    ["required"] = new JsonArray("date", "verdict", "headline"),
                    ["properties"] = new JsonObject
                    {
                        ["date"] = new JsonObject { ["type"] = "string", ["format"] = "date" },
                        ["verdict"] = new JsonObject
                        {
                            ["type"] = "string",
                            ["enum"] = new JsonArray("Post", "Rest", "DoublePost", "RepostWinner")
                        },
                        ["platform"] = new JsonObject
                        {
                            ["type"] = new JsonArray("string", "null"),
                            ["enum"] = new JsonArray("Instagram", "TikTok", "YouTube", "X", "LinkedIn", null)
                        },
                        ["headline"] = new JsonObject { ["type"] = "string", ["minLength"] = 4, ["maxLength"] = 160 }
                    }
                }
            }
        }
    };
}
