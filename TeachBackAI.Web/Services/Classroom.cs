using Microsoft.EntityFrameworkCore;
using TeachBackAI.Web.Data;
namespace TeachBackAI.Web.Services;

public class Classroom(ClassroomDb db, Alex alex)
{
    public const int MaxTurns = 12;
    public IQueryable<TeachingSession> Sessions(Guid owner) => db.Sessions.Where(s => s.StudentId == owner)
        .Include(s => s.Topic).Include(s => s.Report).OrderByDescending(s => s.StartedAt);
    public Task<TeachingSession?> Load(Guid owner, Guid id) => Sessions(owner)
        .Include(s => s.Topic).ThenInclude(t => t.Misconceptions).Include(s => s.Messages).AsSplitQuery()
        .SingleOrDefaultAsync(s => s.Id == id);

    public async Task CreateStudent(Guid id)
    {
        var student = new Student { Id = id };
        db.Students.Add(student);
        var topic = await db.Topics.Include(t => t.Misconceptions).SingleAsync(t => t.Id == 3);
        var sample = new TeachingSession
        {
            StudentId = id,
            Topic = topic,
            StartedAt = DateTime.UtcNow.AddDays(-1),
            CompletedAt = DateTime.UtcNow.AddDays(-1).AddMinutes(3),
            Report = new Assessment { Sample = true }
        };
        sample.Messages.Add(new() { Content = topic.Opening, Source = "Fictional example" });
        sample.Messages.Add(new() { Speaker = "You", Source = "Fictional example", Content = "A while loop checks its condition before each iteration." });
        db.Add(sample);
        await db.SaveChangesAsync();
    }

    public async Task<TeachingSession> Start(Guid owner, int topicId, bool challenge, CancellationToken ct = default,
        string? persona = null, string? language = null)
    {
        var topic = await db.Topics.Include(t => t.Misconceptions).SingleOrDefaultAsync(t => t.Id == topicId)
            ?? throw new InvalidOperationException("Choose a listed topic.");
        var s = new TeachingSession
        {
            StudentId = owner, Topic = topic, TopicId = topic.Id,
            Persona = TeachingOptions.Persona(persona),
            Language = TeachingOptions.Language(language)
        };
        if (challenge) s.MisconceptionId = topic.Misconceptions.First().Id;
        ChatMessage? opening = null;
        if (!alex.IsLocal)
        {
            if (!challenge && topic.Misconceptions.Count > 0)
                s.HiddenMisconceptionId = topic.Misconceptions[Random.Shared.Next(topic.Misconceptions.Count)].Id;
            opening = await alex.Reply(s, await RecentQuestions(s, ct), ct);
        }
        if (opening != null) s.Messages.Add(opening);
        else
        {
            s.HiddenMisconceptionId = null;
            await AskPractice(s, challenge);
        }
        db.Sessions.Add(s);
        await db.SaveChangesAsync();
        return s;
    }

    private Task<List<string>> RecentQuestions(TeachingSession s, CancellationToken ct) =>
        db.Set<ChatMessage>().Where(m => m.Source == "Gemini" && db.Sessions.Any(old =>
            old.Id == m.TeachingSessionId && old.StudentId == s.StudentId && old.TopicId == s.TopicId && old.Id != s.Id))
            .OrderByDescending(m => m.Id).Select(m => m.Content).ToListAsync(ct);

    private async Task AskPractice(TeachingSession s, bool challenge)
    {
        var history = await db.Set<ChatMessage>()
            .Where(m => m.Source == Practice.Source && db.Sessions.Any(old =>
                old.Id == m.TeachingSessionId && old.StudentId == s.StudentId && old.TopicId == s.TopicId))
            .Select(m => m.Content).ToListAsync();
        var card = Practice.Next(s, history, challenge) ?? Practice.Next(s, history, false);
        if (card == null) throw new InvalidOperationException("Live AI is unavailable and there are no reviewed practice questions for this topic.");
        s.Messages.Add(new() { Source = Practice.Source, Content = card.Question, PracticeCardJson = System.Text.Json.JsonSerializer.Serialize(card) });
    }

    public async Task Update(TeachingSession s, int version, string action, string input, CancellationToken ct)
    {
        if (s.CompletedAt.HasValue || s.Version != version) throw new InvalidOperationException("This session changed. Reload the teaching room.");
        var turns = s.Messages.Count(m => m.Speaker == "You");
        if (action == "send" && s.Language == "kk" && input.Length <= 2000 && AnswerLanguage.HasEnglishWords(input))
            throw new AnswerLanguageException();
        switch (action)
        {
            case "send" when Practice.Started(s):
            case "skip" when Practice.Started(s):
                if (Practice.Answered(s) >= Practice.Length) throw new InvalidOperationException("Finish this completed practice set.");
                input = action == "skip" ? Practice.Skip : input.Trim();
                if (input.Length is 0 or > 2000) throw new InvalidOperationException("Enter a short answer or choose Skip.");
                s.Messages.Add(new() { Speaker = "You", Source = "Teacher", Content = input });
                if (Practice.Answered(s) < Practice.Length) await AskPractice(s, false);
                break;
            case "send":
                input = input.Trim();
                if (input.Length is 0 or > 2000 || turns >= MaxTurns) throw new InvalidOperationException("Send 1–2,000 characters within the turn limit.");
                s.Messages.Add(new() { Speaker = "You", Source = "Teacher", Content = input });
                if (turns + 1 < MaxTurns)
                {
                    var reply = await alex.Reply(s, await RecentQuestions(s, ct), ct);
                    if (reply != null) s.Messages.Add(reply);
                    else await AskPractice(s, false);
                }
                break;
            case "challenge" when Practice.Started(s):
                if (s.MisconceptionId.HasValue || Practice.Answered(s) >= Practice.Length) throw new InvalidOperationException("Challenge unavailable.");
                s.MisconceptionId = s.Topic.Misconceptions.First().Id;
                await AskPractice(s, true);
                break;
            case "challenge" when turns < MaxTurns:
                if (s.MisconceptionId.HasValue) throw new InvalidOperationException("This challenge has already started.");
                s.MisconceptionId = s.Topic.Misconceptions.First().Id;
                var challenge = await alex.Reply(s, await RecentQuestions(s,ct), ct, introduceChallenge:true);
                if (challenge != null) s.Messages.Add(challenge);
                else await AskPractice(s,true);
                break;
            case "finish":
                s.Report = Practice.Started(s) ? Practice.Grade(s) : await alex.AssessSession(s, ct);
                s.CompletedAt = DateTime.UtcNow;
                break;
            default: throw new InvalidOperationException("This action is unavailable. Explain an idea before finishing.");
        }
        s.Version++;
        await db.SaveChangesAsync(ct);
    }
}
