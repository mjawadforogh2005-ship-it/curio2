using System.Text.Json;
using TeachBackAI.Web.Data;
namespace TeachBackAI.Web.Services;

public static class Reports
{
    public static Assessment Parse(string json)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        int Score(string name, int max)
        {
            if (!root.TryGetProperty(name, out var value) || !value.TryGetInt32(out var score) || score < 0 || score > max)
                throw new FormatException($"Invalid rubric field {name}");
            return score;
        }
        string Feedback(string name)
        {
            if (!root.TryGetProperty(name, out var value) || value.ValueKind != JsonValueKind.String ||
                value.GetString()?.Trim() is not { Length: > 0 and <= 1500 } feedback)
                throw new FormatException($"Invalid feedback field {name}");
            return feedback;
        }
        return new Assessment
        {
            Accuracy = Score("accuracy", 30),
            Understanding = Score("understanding", 25),
            Clarity = Score("clarity", 15),
            Examples = Score("examples", 15),
            Correction = Score("correction", 15),
            Strengths = Feedback("strengths"),
            Improve = Feedback("improve"),
            Mistakes = Feedback("mistakes"),
            Corrected = Feedback("corrected"),
            Next = Feedback("next"),
            Summary = Feedback("summary")
        };
    }

    public static Assessment Sample(Topic t) => new()
    {
        Sample = true,
        Accuracy = 24,
        Understanding = 19,
        Clarity = 13,
        Examples = 9,
        Correction = 12,
        Strengths = "The sample teacher distinguishes the key concepts.",
        Mistakes = "The fictional example omits a step in the explanation.",
        Improve = t.Objectives,
        Corrected = t.Misconceptions.First().Correction,
        Next = t.FollowUp,
        Summary = "Illustrative feedback for a fictional explanation. Your own responses have not been graded."
    };
}
