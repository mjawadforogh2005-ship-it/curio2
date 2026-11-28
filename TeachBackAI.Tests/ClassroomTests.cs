using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using TeachBackAI.Web.Data;
using TeachBackAI.Web.Services;

namespace TeachBackAI.Tests;

public class ClassroomTests
{
    private const string Valid = """{"accuracy":27,"understanding":23,"clarity":14,"examples":12,"correction":13,"strengths":"Accurate distinction.","mistakes":"No routing example.","improve":"Trace a packet.","corrected":"The two addresses serve different purposes.","next":"Describe a second hop.","summary":"IP supports routing."}""";

    private sealed class ModelStub : IGeneration
    {
        public List<string> Transcripts { get; } = [];
        public Task<string?> Generate(string instruction, string transcript, bool json, CancellationToken token)
        {
            Transcripts.Add(transcript);
            return Task.FromResult<string?>(json ? Valid : $"Can you explain hop {Transcripts.Count}?");
        }
    }

    [Fact]
    public async Task CompleteClassroomWorkflow()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<ClassroomDb>().UseSqlite(connection).Options;
        await using var db = new ClassroomDb(options);
        await db.Database.MigrateAsync();
        Assert.Equal(3, await db.Topics.CountAsync());
        var stub = new ModelStub();
        var alex = new Alex(stub);
        var classroom = new Classroom(db, alex);
        var owner = Guid.NewGuid();
        await classroom.CreateStudent(owner);
        var s = await classroom.Start(owner, 1, false);
        await classroom.Update(s, 0, "send", "IP supports routing.", default);
        Assert.Equal("Gemini", s.Messages.Last().Source);
        await classroom.Update(s, 1, "challenge", "", default);
        Assert.Contains(s.Topic.Misconceptions.Single().Statement, stub.Transcripts.Last());
        Assert.Equal("Gemini", s.Messages.Last().Source);
        await classroom.Update(s, 2, "send", "MAC addresses identify local interfaces.", default);
        await Assert.ThrowsAsync<InvalidOperationException>(() => classroom.Update(s, 1, "finish", "", default));
        await classroom.Update(s, 3, "finish", "", default);
        db.ChangeTracker.Clear();
        var saved = await classroom.Load(owner, s.Id);
        Assert.NotNull(saved!.CompletedAt);
        Assert.Equal(6, saved.Messages.Count);
        Assert.False(saved.Report!.Sample);
        Assert.Equal(89, saved.Report.Total);
        Assert.Null(await classroom.Load(Guid.NewGuid(), s.Id));

        {
            Assert.Contains("IP supports routing.", stub.Transcripts.Last());
            Assert.Contains("MAC addresses identify local interfaces.", stub.Transcripts.Last());
            Assert.Contains("Can you explain hop 1?", stub.Transcripts.Last());
        }
    }

    private sealed class QueuedModel(params string[] replies) : IGeneration
    {
        public Queue<string> Replies { get; } = new(replies);
        public Task<string?> Generate(string instruction,string transcript,bool json,CancellationToken token) =>
            Task.FromResult<string?>(Replies.Dequeue());
    }

    [Fact]
    public async Task RepeatsAreRetriedAndMissingLiveAssessmentsHaveNoGrade()
    {
        var model=new QueuedModel("Good idea. Why use a router?", "What changes at the next hop?", "invalid JSON");
        var alex=new Alex(model);
        var s=new TeachingSession {Topic=new Topic()};
        var reply=await alex.Reply(s,["Why use a router?"],default);
        Assert.Equal("What changes at the next hop?",reply!.Content);
        s.Messages.Add(new ChatMessage { Speaker="You",Content="I don't know." });
        Assert.Equal(0,(await alex.AssessSession(s,default)).Total);
        s.Messages.Add(new ChatMessage { Speaker="You",Content="It forwards packets." });
        Assert.True((await alex.AssessSession(s,default)).Sample);
        Assert.Empty(model.Replies);
    }

    [Theory]
    [InlineData(1, 0)]
    [InlineData(2, 2)]
    [InlineData(3, 5)]
    public async Task PracticeGradesRealAnswersAndExhaustsUnseenQuestionsFirst(int topic, int correct)
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var db = new ClassroomDb(new DbContextOptionsBuilder<ClassroomDb>().UseSqlite(connection).Options);
        await db.Database.MigrateAsync();
        var owner = Guid.NewGuid();
        var classroom = new Classroom(db, new Alex(new LocalGeneration()));
        await classroom.CreateStudent(owner);
        var seen = new HashSet<string>();
        for (int set = 0; set < 2; set++)
        {
            var session = await classroom.Start(owner, topic, false);
            for (int i = 0; i < 5; i++)
            {
                db.ChangeTracker.Clear();
                session = (await classroom.Load(owner, session.Id))!;
                var current = Practice.Review(session).Last().Card;
                Assert.True(seen.Add(current.Question));
                string input = i < correct ? current.Answer.ToUpperInvariant() : "unrelated answer";
                await classroom.Update(session, session.Version, i >= correct && i % 2 == 0 ? "skip" : "send", input, default);
            }
            await classroom.Update(session, session.Version, "finish", "", default);
            db.ChangeTracker.Clear();
            var saved = await classroom.Load(owner, session.Id);
            Assert.Equal(20 * correct, saved!.Report!.Total);
        }
        var unanswered = await classroom.Start(owner, topic, true);
        await classroom.Update(unanswered, 0, "finish", "", default);
        Assert.Equal(0, unanswered.Report!.PracticePercent);
    }

    [Theory]
    [InlineData("accuracy", 31)]
    [InlineData("understanding", 26)]
    [InlineData("clarity", 16)]
    [InlineData("examples", -1)]
    [InlineData("correction", 16)]
    public void RejectOutOfRangeScore(string field, int value)
    {
        var invalid = System.Text.Json.Nodes.JsonNode.Parse(Valid)!;
        invalid[field] = value;
        Assert.Throws<FormatException>(() => Reports.Parse(invalid.ToJsonString()));
    }
}
