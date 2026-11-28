using System.Text.RegularExpressions;
using TeachBackAI.Web.Data;

namespace TeachBackAI.Web.Services;

public record PracticeCard(string Question, string Answer, params string[] Alternatives)
{
    private static string Normalize(string value) =>
        Regex.Replace(value.ToLowerInvariant().Trim().TrimEnd('.', '?', '!'), @"[\s-]+", " ");

    public bool Accepts(string value) =>
        Alternatives.Prepend(Answer).Any(a => Normalize(a) == Normalize(value));
}

public static class Practice
{
    public const int Length = 5;
    public const string Source = "Local short answer";
    public const string Skip = "Skipped";
    private static readonly Dictionary<int, PracticeCard[]> Banks = new()
    {
        [1] = [
            new("Which address does a router use for IP routing: destination IP or destination MAC?", "destination IP", "IP", "IP address", "destination IP address"),
            new("On Ethernet, which address identifies the next interface on the local link: IP or MAC?", "MAC", "MAC address"),
            new("How many bits are in an IPv4 address?", "32", "32 bits"),
            new("How many bits are in an IPv6 address?", "128", "128 bits"),
            new("Which protocol resolves a local IPv4 address to an Ethernet MAC address?", "ARP", "address resolution protocol"),
            new("Which service can lease an IPv4 address to a laptop joining a network?", "DHCP", "DHCP server", "dynamic host configuration protocol"),
            new("How many octets are in an IPv4 address?", "4", "four", "4 octets"),
            new("Which device normally forwards an IP packet between subnets: a router or a hub?", "router", "a router"),
            new("How many bits are in a standard Ethernet MAC address?", "48", "48 bits"),
            new("For a remote destination, does the first Ethernet frame target the gateway MAC or the remote server MAC?", "gateway MAC", "the gateway MAC", "gateway MAC address")
        ],
        [2] = [
            new("Which OS component chooses the next runnable thread: scheduler or file system?", "scheduler", "the scheduler", "CPU scheduler"),
            new("Which resource is measured in processor time slices: CPU or disk space?", "CPU", "processor"),
            new("What is a running instance of a program called?", "process", "a process"),
            new("Which software communicates with a particular hardware device: driver or compiler?", "driver", "device driver", "a driver"),
            new("Which OS subsystem organizes named files and directories?", "file system", "filesystem", "the file system"),
            new("Which mechanism gives each process its own virtual address space: virtual memory or scheduling?", "virtual memory"),
            new("A thread waiting for disk input is blocked or runnable?", "blocked", "waiting"),
            new("What is saving one thread’s CPU state and restoring another’s called?", "context switch", "context switching", "a context switch"),
            new("Which part of the OS executes privileged operations: kernel or shell?", "kernel", "the kernel"),
            new("Which unit shares its process’s address space: thread or separate process?", "thread", "a thread")
        ],
        [3] = [
            new("How many times does this body run: for (int i = 0; i < 3; i++) { }?", "3", "three", "3 times"),
            new("If a while condition starts false, how many times does its body run?", "0", "zero", "never", "0 times"),
            new("Which C# keyword immediately exits the nearest loop?", "break"),
            new("Which C# keyword skips the rest of the current iteration?", "continue"),
            new("Which loop checks its condition after executing the body: while or do-while?", "do-while", "do while"),
            new("What is n after this loop: int n = 2; while (n < 7) n += 2; ?", "8", "eight"),
            new("How many iterations run: for (int i = 5; i >= 1; i -= 2) { }?", "3", "three", "3 times"),
            new("Which keyword iterates directly over the elements of a C# array?", "foreach"),
            new("What is the final sum: int s = 0; for (int i = 1; i <= 3; i++) s += i; ?", "6", "six"),
            new("An outer loop runs twice and its inner loop runs four times each time. How many inner iterations occur?", "8", "eight", "8 times")
        ]
    };

    private static readonly Dictionary<int, PracticeCard[]> Challenges = new()
    {
        [1] = [
            new("Alex says IP and MAC have identical jobs. Which one supports routing between networks?", "IP", "IP address", "destination IP"),
            new("Alex wants to route across the Internet using only Ethernet MAC addresses. Which address type is missing?", "IP", "IP address"),
            new("Alex says an IPv4 address is the same thing as an Ethernet MAC address. Which one is 32 bits long?", "IPv4", "IPv4 address", "IP")
        ],
        [2] = [
            new("Alex thinks each running app needs its own core. Can two runnable apps share one core over time? Answer yes or no.", "yes", "they can"),
            new("Alex assigns a dedicated core to every app. Which OS component can share a core between runnable threads?", "scheduler", "CPU scheduler", "the scheduler"),
            new("Alex thinks switching apps always requires a second core. What switch saves and restores thread state?", "context switch", "context switching")
        ],
        [3] = [
            new("Alex says every for loop runs ten times. How many iterations run with i = 0, i < 2, and i++?", "2", "two", "2 times"),
            new("Alex predicts ten iterations. How many run with i = 10, i < 10, and i++?", "0", "zero", "none"),
            new("Alex says a for loop must finish ten iterations. Which keyword can exit on the first iteration?", "break")
        ]
    };

    public static IEnumerable<PracticeCard> Cards(int topic, bool challenge) =>
        (challenge ? Challenges : Banks).GetValueOrDefault(topic) ?? [];

    public static PracticeCard? Next(TeachingSession s, IEnumerable<string> history, bool challenge)
    {
        var asked = s.Messages.Where(m => m.Speaker == "Alex").Select(m => m.Content).ToHashSet();
        var counts = history.CountByQuestion();
        return Cards(s.TopicId, challenge).Where(c => !asked.Contains(c.Question))
            .OrderBy(c => counts.GetValueOrDefault(c.Question)).ThenBy(_ => Random.Shared.Next()).FirstOrDefault();
    }

    private static Dictionary<string, int> CountByQuestion(this IEnumerable<string> questions) =>
        questions.GroupBy(q => q).ToDictionary(g => g.Key, g => g.Count());

    public static bool Started(TeachingSession s) => s.Messages.Any(m => m.Source == Source);
    public static int Answered(TeachingSession s) => Review(s).Count(x => x.Response != null);

    public static List<(PracticeCard Card, string? Response)> Review(TeachingSession s)
    {
        var cards = Cards(s.TopicId, false).Concat(Cards(s.TopicId, true)).ToDictionary(c => c.Question);
        var rows = new List<(PracticeCard, string?)>();
        var messages = s.Messages.OrderBy(m => m.Id == 0 ? int.MaxValue : m.Id).ToList();
        for (var i = 0; i < messages.Count; i++)
        {
            if (messages[i].Source != Source || !cards.TryGetValue(messages[i].Content, out var card)) continue;
            var reply = messages.ElementAtOrDefault(i + 1);
            rows.Add((card, reply?.Speaker == "You" ? reply.Content : null));
        }
        return rows;
    }

    public static Assessment Grade(TeachingSession s)
    {
        var correct = Review(s).Count(row => row.Response != null && row.Card.Accepts(row.Response));
        return new Assessment
        {
            PracticePercent = 100 * correct / Length,
            Summary = $"{correct} of {Length} correct. Each check is worth 20 points. Skipped and unfinished checks earn zero."
        };
    }
}
