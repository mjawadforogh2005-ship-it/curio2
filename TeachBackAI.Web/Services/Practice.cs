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
    private static readonly Dictionary<int, PracticeCard[]> LegacyBanks = new()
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

    private static readonly Dictionary<int, PracticeCard[]> LegacyChallenges = new()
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

    // Previous wording remains an answer-key lookup for transcripts saved before this revision.
    private static readonly Dictionary<int, PracticeCard[]> Banks = new()
    {
        [1] = [
            new("Host 192.0.2.70/26 sends to 192.0.2.126. Its gateway is 192.0.2.65 and its ARP cache is empty. Which IPv4 address does it ARP for?", "192.0.2.126"),
            new("Host 192.0.2.70/26 sends to 192.0.2.130. Its only routes are its connected subnet and default via 192.0.2.65. Which IP does it resolve to a MAC?", "192.0.2.65"),
            new("A router has routes 10.0.0.0/8 via A, 10.20.0.0/16 via B and 10.20.4.128/25 via C. Which next hop carries a packet to 10.20.4.127?", "B", "hop B"),
            new("In 198.51.100.128/27, the gateway uses the lowest usable address. What is the highest usable address another host may take?", "198.51.100.158"),
            new("An Ethernet packet path is H → R1 → R2 → S, with a switch on each link. Without NAT, how many times is the destination MAC replaced while forwarding this packet?", "2", "twice", "two"),
            new("A /24 is split into four equal subnets. What is the broadcast address of the subnet containing 203.0.113.155?", "203.0.113.191"),
            new("Two workstations use 192.0.2.62/26 and 192.0.2.65/26. The first uses gateway 192.0.2.1. Which IP owns the destination MAC on its first frame to the second?", "192.0.2.1"),
            new("A host caches its gateway MAC. It sends one packet each to five remote IPs through this gateway before the cache expires. How many new ARP requests must it send for these deliveries?", "0", "zero", "none"),
            new("A router receives a unicast IPv4 packet with TTL 4. After this router and one more router forward it, what TTL does the destination receive?", "2", "two"),
            new("Two /26 subnets begin at 198.51.100.0 and 198.51.100.64. Give the single CIDR prefix covering exactly those two subnets.", "198.51.100.0/25")
        ],
        [2] = [
            new("One core uses round robin with a 2 ms quantum. A, B, C arrive together in that order and need 5, 3, 1 ms of CPU. With no overhead, at what time does B finish?", "8", "8 ms"),
            new("Using FIFO with three initially empty page frames, how many faults occur for references A, B, C, A, D, A?", "5", "five"),
            new("Using LRU with three empty frames, references arrive A, B, C, A, D, B. How many page faults occur?", "5", "five"),
            new("A process needs 11 ms of CPU. Its turnaround time is 24 ms and it spent 5 ms blocked on I/O. With zero overhead, how many ms was it ready but waiting?", "8", "8 ms"),
            new("Nonpreemptive shortest-job-first runs one core. A arrives at t=0 needing 5 ms; B at t=1 needing 4; C at t=2 needing 1. How long does B wait before first running?", "5", "5 ms"),
            new("With 4 KiB pages and zero-based page numbers, virtual page 2 maps to physical frame 5. Give the decimal physical byte address for virtual address 8200.", "20488", "20,488"),
            new("A parent shares six writable pages with a child after fork using copy-on-write. The child writes pages 1, 1, 3 and 5; the parent only reads. How many additional physical pages are needed?", "3", "three"),
            new("A counting semaphore starts at 2. Four threads each acquire once before any releases. After one holder releases and one waiter resumes, how many threads are still waiting?", "1", "one"),
            new("A has 2 ms CPU, then 5 ms I/O, then 1 ms CPU. B needs 4 ms CPU and is ready at time 0. A runs first on one core, and I/O overlaps B. How many ms is the core idle before both finish?", "1", "1 ms"),
            new("A mutex sequence is A locks X, B locks Y, A waits for Y, B waits for X. If both threads must acquire X before Y, which necessary deadlock condition does this rule eliminate?", "circular wait", "circular waiting")
        ],
        [3] = [
            new("Trace C#: int s=0; for(int i=1;i<=7;i++){ if(i%3==0) continue; s+=i; } What is s?", "19", "nineteen"),
            new("Trace C#: int n=25,k=0; while(n>1){ n/=2; k+=n%2; } What is k?", "2", "two"),
            new("Trace C#: int s=0; for(int i=1;i<=4;i++) for(int j=0;j<i;j++) if((i+j)%2==0) s++; What is s?", "4", "four"),
            new("Trace C#: int i=0,s=0; while(i++<4){ if(i==2) continue; s+=i; } What is s+i after the loop?", "13", "thirteen"),
            new("Trace C#: int n=3,k=0; do { k+=n; n-=2; } while(n>=0); What is k*n?", "-4", "minus four"),
            new("Trace C#: int s=0; for(int i=1;i<=3;i++){ for(int j=1;j<=4;j++){ if(j>i) break; s+=j; } } What is s?", "10", "ten"),
            new("Trace C#: int x=1,k=0; while(x<20){ x=2*x+1; k++; } What is x-k?", "27", "twenty-seven"),
            new("Trace C#: int s=0; for(int i=16;i>0;i/=2){ if(i==4) continue; s+=i; } What is s?", "27", "twenty-seven"),
            new("Trace C#: int n=1234,s=0; while(n>0){ s=s*10+n%10; n/=10; } What is s%100?", "21", "twenty-one"),
            new("Trace C#: int s=0; for(int i=0;i<5;i++){ if(i==3) break; s+=i*i; } What is s?", "5", "five")
        ]
    };

    private static readonly Dictionary<int, PracticeCard[]> Challenges = new()
    {
        [1] = [
            new("Alex says remote IP and first-hop MAC identify the same interface. Host .10 sends to a remote host through gateway .1. The host, gateway and remote host have MAC labels A, B and C respectively. Which MAC label appears in the first frame's destination field?", "B"),
            new("Alex expects both destination addresses to change at every hop. On H → R1 → R2 → S, with no NAT or tunneling, how many distinct destination IPv4 addresses appear across the three data frames carrying one packet?", "1", "one"),
            new("Alex says keeping the destination IP also preserves the destination MAC. One packet crosses three routers over four Ethernet links with distinct interface MACs. How many distinct destination MACs appear on those links?", "4", "four")
        ],
        [2] = [
            new("Alex says two running apps require two cores. One core alternates A and B, both ready at t=0, with a 2 ms quantum. A needs 4 ms, B needs 3; A goes first. At what time does B finish without overhead?", "7", "7 ms"),
            new("Alex thinks three CPU-bound apps must own three cores. On one core, each needs 6 ms of CPU. With no overhead and no idle time, how many ms elapse until all finish?", "18", "18 ms"),
            new("Alex infers separate cores from overlapping app lifetimes. A runs 2 ms, blocks 4 ms, then runs 2 ms. During the block B runs 3 ms and finishes. On one core, how many ms is the CPU busy from start to finish?", "7", "7 ms")
        ],
        [3] = [
            new("Alex predicts ten body entries because the bound is 10. Trace for(int i=1;i<10;i=2*i+1). How many times is the body entered?", "3", "three"),
            new("Alex predicts ten additions. In for(int i=0;i<10;i++){ if(i%2==0) continue; if(i>6) break; sum+=i; }, how many additions execute?", "3", "three"),
            new("Alex predicts ten inner body entries per outer pass. For i=1 through 3 inclusive, each inner loop is for(int j=i;j<10;j+=3). How many inner entries occur in total?", "9", "nine")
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
        var cards = Cards(s.TopicId, false).Concat(Cards(s.TopicId, true))
            .Concat(LegacyBanks.GetValueOrDefault(s.TopicId) ?? [])
            .Concat(LegacyChallenges.GetValueOrDefault(s.TopicId) ?? []).ToDictionary(c => c.Question);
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
