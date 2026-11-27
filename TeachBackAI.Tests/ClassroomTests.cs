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
            return Task.FromResult<string?>(json ? Valid : "Can you explain the next hop?");
        }
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task CompleteClassroomWorkflow(bool offline)
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<ClassroomDb>().UseSqlite(connection).Options;
        await using var db = new ClassroomDb(options);
        await db.Database.MigrateAsync();
        Assert.Equal(3, await db.Topics.CountAsync());
        var stub = new ModelStub();
        var alex = new Alex(offline ? Gemini.Create(new ConfigurationBuilder().Build(), NullLogger<Gemini>.Instance) : stub);
        var classroom = new Classroom(db, alex);
        var owner = Guid.NewGuid();
        await classroom.CreateStudent(owner);
        var s = await classroom.Start(owner, 1, false);
        await classroom.Update(s, 0, "send", "IP supports routing.", default);
        Assert.Equal(offline ? "Local demo" : "Gemini", s.Messages.Last().Source);
        await classroom.Update(s, 1, "challenge", "", default);
        Assert.Contains(s.Topic.Misconceptions.Single().Statement, s.Messages.Last().Content);
        await classroom.Update(s, 2, "send", "MAC addresses identify local interfaces.", default);
        await Assert.ThrowsAsync<InvalidOperationException>(() => classroom.Update(s, 1, "finish", "", default));
        await classroom.Update(s, 3, "finish", "", default);
        db.ChangeTracker.Clear();
        var saved = await classroom.Load(owner, s.Id);
        Assert.NotNull(saved!.CompletedAt);
        Assert.Equal(6, saved.Messages.Count);
        Assert.Equal(offline, saved.Report!.Sample);
        Assert.Equal(offline ? 77 : 89, saved.Report.Total);
        Assert.Null(await classroom.Load(Guid.NewGuid(), s.Id));
        if (!offline)
        {
            Assert.Contains("IP supports routing.", stub.Transcripts.Last());
            Assert.Contains("MAC addresses identify local interfaces.", stub.Transcripts.Last());
            Assert.Contains("Can you explain the next hop?", stub.Transcripts.Last());
        }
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
