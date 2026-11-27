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
            Report = Reports.Sample(topic)
        };
        sample.Messages.Add(new() { Content = topic.Opening, Source = "Fictional example" });
        sample.Messages.Add(new() { Speaker = "You", Source = "Fictional example", Content = "A while loop checks its condition before each iteration." });
        db.Add(sample);
        await db.SaveChangesAsync();
    }

    public async Task<TeachingSession> Start(Guid owner, int topicId, bool challenge)
    {
        var topic = await db.Topics.Include(t => t.Misconceptions).SingleOrDefaultAsync(t => t.Id == topicId)
            ?? throw new InvalidOperationException("Choose a listed topic.");
        var s = new TeachingSession { StudentId = owner, Topic = topic };
        if (challenge) AddChallenge(s);
        else s.Messages.Add(new() { Content = topic.Opening });
        db.Sessions.Add(s);
        await db.SaveChangesAsync();
        return s;
    }

    private static void AddChallenge(TeachingSession s)
    {
        if (s.MisconceptionId.HasValue) throw new InvalidOperationException("This challenge has already started.");
        var misconception = s.Topic.Misconceptions.OrderBy(m => m.Id).First();
        s.MisconceptionId = misconception.Id;
        s.Messages.Add(new() { Content = $"I think this is true: “{misconception.Statement}” Where did I go wrong?", Source = "Find My Mistake" });
    }

    public async Task Update(TeachingSession s, int version, string action, string input, CancellationToken ct)
    {
        if (s.CompletedAt.HasValue || s.Version != version) throw new InvalidOperationException("This session changed. Reload the teaching room.");
        var turns = s.Messages.Count(m => m.Speaker == "You");
        switch (action)
        {
            case "send":
                input = input.Trim();
                if (input.Length is 0 or > 2000 || turns >= MaxTurns) throw new InvalidOperationException("Send 1–2,000 characters within the turn limit.");
                s.Messages.Add(new() { Speaker = "You", Source = "Teacher", Content = input });
                s.Messages.Add(await alex.Reply(s, ct));
                break;
            case "challenge" when turns < MaxTurns: AddChallenge(s); break;
            case "finish" when turns > 0:
                s.Report = await alex.AssessSession(s, ct);
                s.CompletedAt = DateTime.UtcNow;
                break;
            default: throw new InvalidOperationException("This action is unavailable. Explain an idea before finishing.");
        }
        s.Version++;
        await db.SaveChangesAsync(ct);
    }
}
