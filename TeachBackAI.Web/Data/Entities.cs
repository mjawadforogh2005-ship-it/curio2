using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TeachBackAI.Web.Data;

public class Student
{
    public Guid Id { get; set; }
    public string DisplayName { get; set; } = "Guest teacher";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class Topic
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public string Subject { get; set; } = "";
    public string Description { get; set; } = "";
    public string Difficulty { get; set; } = "Foundations";
    public string Objectives { get; set; } = "";
    public string ExpectedKnowledge { get; set; } = "";
    public string Opening { get; set; } = "";
    public string FollowUp { get; set; } = "";
    public List<Misconception> Misconceptions { get; set; } = [];
}

public class Misconception
{
    public int Id { get; set; }
    public int TopicId { get; set; }
    public string Statement { get; set; } = "";
    public string Correction { get; set; } = "";
}

public class TeachingSession
{
    public Guid Id { get; set; }
    public Guid StudentId { get; set; }
    public int TopicId { get; set; }
    public Topic Topic { get; set; } = null!;
    public DateTime StartedAt { get; set; } = DateTime.UtcNow;
    public DateTime? CompletedAt { get; set; }
    public int? MisconceptionId { get; set; }
    public int? HiddenMisconceptionId { get; set; }
    public string Persona { get; set; } = TeachingOptions.DefaultPersona;
    public string Language { get; set; } = TeachingOptions.DefaultLanguage;
    [ConcurrencyCheck] public int Version { get; set; }
    public Assessment? Report { get; set; }
    public List<ChatMessage> Messages { get; set; } = [];
}

public class ChatMessage
{
    public int Id { get; set; }
    public Guid TeachingSessionId { get; set; }
    public string Speaker { get; set; } = "Alex";
    public string? PracticeCardJson { get; set; }
    public string Source { get; set; } = "Lesson card";
    public string Content { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class Assessment
{
    [Key] public Guid TeachingSessionId { get; set; }
    public int Accuracy { get; set; }
    public int Understanding { get; set; }
    public int Clarity { get; set; }
    public int Examples { get; set; }
    public int Correction { get; set; }
    public string Strengths { get; set; } = "";
    public string Improve { get; set; } = "";
    public string Mistakes { get; set; } = "";
    public string Corrected { get; set; } = "";
    public string Next { get; set; } = "";
    public string Summary { get; set; } = "";
    public bool Sample { get; set; }
    public int? PracticePercent { get; set; }
    [NotMapped] public int Total => PracticePercent ?? (Accuracy + Understanding + Clarity + Examples + Correction);
}
