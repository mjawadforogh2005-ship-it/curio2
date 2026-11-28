using System.Text.RegularExpressions;
using System.Text.Json;
using TeachBackAI.Web.Data;

namespace TeachBackAI.Web.Services;

public record PracticeCard(string Question, string Answer, params string[] Alternatives)
{
    public string? Russian { get; init; }
    public string? Kazakh { get; init; }
    public string? RussianAnswer { get; init; }
    public string? KazakhAnswer { get; init; }
    public string DisplayAnswer(string language) => language switch
    {
        "ru" => RussianAnswer ?? Answer,
        "kk" => KazakhAnswer ?? Answer,
        _ => Answer
    };

    private static string Normalize(string value) =>
        Regex.Replace(value.ToLowerInvariant().Trim().TrimEnd('.', '?', '!'), @"\s+", " ");

    private static readonly Dictionary<string, string> KazakhNumbers = new()
    {
        ["нөл"] = "0", ["бір"] = "1", ["екі"] = "2", ["үш"] = "3", ["төрт"] = "4",
        ["бес"] = "5", ["алты"] = "6", ["жеті"] = "7", ["сегіз"] = "8", ["тоғыз"] = "9",
        ["он"] = "10", ["он үш"] = "13", ["он сегіз"] = "18", ["он тоғыз"] = "19",
        ["жиырма бір"] = "21", ["жиырма жеті"] = "27", ["минус төрт"] = "-4"
    };

    public bool Accepts(string value, string language)
    {
        bool Matches(string claim)
        {
            if (language == "kk") claim = KazakhNumbers.GetValueOrDefault(Normalize(claim), claim);
            return Accepts(claim);
        }

        // Recognize a result explicitly attributed to the requested quantity in prose.
        // Keep the full unit/token together so a substring of an IP or decimal cannot score.
        bool StatedValue(string sentence)
        {
            if (Regex.IsMatch(sentence, @"(?i)\b(?:not|never|maybe|or|не|или|емес|немесе)\b")) return false;
            var result = Regex.Match(sentence, @"(?i)\b(?:TTL|answer|result|total|speed|distance|force|perimeter|it)\s+(?:will be|is|equals|becomes|drops to|decreases to)\s+(?<value>[+-]?[0-9][0-9./]*?(?:\s+[a-zа-яё/]+)?)\s*(?:$|\s+(?:after|at|when|on|for)\b)");
            return result.Success && Matches(result.Groups["value"].Value);
        }

        var text = value.Replace("**", "").Replace("−", "-").Trim();
        if (Matches(text)) return true;
        // Isolate an asserted answer, not intermediate values in the working.
        var explanation = Regex.Split(text, @"(?i)\s+[—–]\s+|\s*[,;:]?\s+(?:because|since|as a result of|потому что|так как|себебі|өйткені)\b|(?<=[.!?])\s+|[;\r\n]+");
        string first = explanation[0].Trim().TrimEnd('.', ',', ':');
        const string label = @"(?i)^(?:(?:therefore|so|значит|итак|демек|сондықтан)[, ]+)?(?:(?:the |my )?(?:final )?(?:answer|result|total|final value|speed|distance|force|perimeter|destination IP|TTL|it)|ответ|итог|жауап|жауабы|нәтиже|TTL|x|s)\s*(?:is\b|equals\b|равен\b|тең\b|[:=—–])\s*";
        string claim = Regex.Replace(first, label, "").Trim();
        if (Matches(claim) || StatedValue(first)) return true;

        // Accept a stated result at the end of a worked solution, e.g. "So the answer is 2".
        var conclusion = Regex.Match(text, @"(?i)(?:\b(?:therefore|so|итак|значит|демек|сондықтан)\b[, ]*|[.!?]\s+)(?<claim>[^.!?]+)[.!?]?\s*$");
        if (conclusion.Success && claim == first)
            return Matches(Regex.Replace(conclusion.Groups["claim"].Value.Trim(), label, ""));
        return false;
    }

    public bool Accepts(string value) =>
        Alternatives.Append(DisplayAnswer("ru")).Append(DisplayAnswer("kk")).Prepend(Answer).Any(a => Normalize(a) == Normalize(value));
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
            new("Host 192.0.2.70/26 sends to 192.0.2.126. Its gateway is 192.0.2.65 and its ARP cache is empty. Which IPv4 address does it ARP for?", "192.0.2.126")
            {
                Russian = "Хост 192.0.2.70/26 отправляет пакет на 192.0.2.126. Шлюз — 192.0.2.65, кэш ARP пуст. Для какого IPv4-адреса хост отправит запрос ARP?",
                Kazakh = "192.0.2.70/26 хосты 192.0.2.126 мекенжайына пакет жібереді. Шлюзі — 192.0.2.65, ARP кэші бос. Хост қай IPv4 мекенжайы үшін ARP сұрауын жібереді?"
            },
            new("Host 192.0.2.70/26 sends to 192.0.2.130. Its only routes are its connected subnet and default via 192.0.2.65. Which IP does it resolve to a MAC?", "192.0.2.65")
            {
                Russian = "Хост 192.0.2.70/26 отправляет пакет на 192.0.2.130. Есть только маршрут в свою подсеть и маршрут по умолчанию через 192.0.2.65. Для какого IP нужен MAC-адрес?",
                Kazakh = "192.0.2.70/26 хосты 192.0.2.130 мекенжайына пакет жібереді. Тек жергілікті ішкі желіге бағыт және 192.0.2.65 арқылы әдепкі бағыт бар. Қай IP үшін MAC мекенжайын анықтау керек?"
            },
            new("A router has routes 10.0.0.0/8 via A, 10.20.0.0/16 via B and 10.20.4.128/25 via C. Which next hop carries a packet to 10.20.4.127?", "B", "hop B")
            {
                Russian = "У маршрутизатора есть маршруты 10.0.0.0/8 через A, 10.20.0.0/16 через B и 10.20.4.128/25 через C. Через какой узел пойдёт пакет к 10.20.4.127?",
                Kazakh = "Маршрутизаторда 10.0.0.0/8 үшін A, 10.20.0.0/16 үшін B және 10.20.4.128/25 үшін C бағыттары бар. 10.20.4.127 мекенжайына пакет қай түйін арқылы өтеді?"
            },
            new("In 198.51.100.128/27, the gateway uses the lowest usable address. What is the highest usable address another host may take?", "198.51.100.158")
            {
                Russian = "В подсети 198.51.100.128/27 шлюз занимает наименьший доступный адрес. Какой наибольший адрес может взять другой хост?",
                Kazakh = "198.51.100.128/27 ішкі желісінде шлюз ең кіші жарамды мекенжайды алады. Басқа хост ала алатын ең үлкен мекенжай қандай?"
            },
            new("An Ethernet packet path is H → R1 → R2 → S, with a switch on each link. Without NAT, how many times is the destination MAC replaced while forwarding this packet?", "2", "twice", "two")
            {
                Russian = "Пакет Ethernet идёт по пути H → R1 → R2 → S. На каждом участке есть коммутатор. Сколько раз изменится MAC-адрес назначения при пересылке без NAT?",
                Kazakh = "Ethernet пакеті H → R1 → R2 → S жолымен өтеді. Әр бөлікте коммутатор бар. NAT болмаса, жіберу кезінде алушының MAC мекенжайы неше рет өзгереді?"
            },
            new("A /24 is split into four equal subnets. What is the broadcast address of the subnet containing 203.0.113.155?", "203.0.113.191")
            {
                Russian = "Сеть /24 разделили на четыре равные подсети. Какой широковещательный адрес у подсети, содержащей 203.0.113.155?",
                Kazakh = "/24 желісі төрт бірдей ішкі желіге бөлінді. 203.0.113.155 кіретін ішкі желінің кең таратылым мекенжайы қандай?"
            },
            new("Two workstations use 192.0.2.62/26 and 192.0.2.65/26. The first uses gateway 192.0.2.1. Which IP owns the destination MAC on its first frame to the second?", "192.0.2.1")
            {
                Russian = "Адреса двух компьютеров — 192.0.2.62/26 и 192.0.2.65/26. Шлюз первого — 192.0.2.1. Какой IP принадлежит получателю первого Ethernet-кадра при отправке с первого компьютера на второй?",
                Kazakh = "Екі компьютердің мекенжайлары — 192.0.2.62/26 және 192.0.2.65/26. Біріншісінің шлюзі — 192.0.2.1. Біріншісі екіншісіне жібергенде алғашқы Ethernet кадрын қабылдайтын интерфейстің IP мекенжайы қандай?"
            },
            new("A host caches its gateway MAC. It sends one packet each to five remote IPs through this gateway before the cache expires. How many new ARP requests must it send for these deliveries?", "0", "zero", "none")
            {
                Russian = "Хост уже знает MAC своего шлюза. До истечения записи кэша он посылает через этот шлюз по пакету на пять удалённых IP. Сколько новых запросов ARP потребуется?",
                Kazakh = "Хост шлюздің MAC мекенжайын кэште сақтайды. Жазба ескіргенше осы шлюз арқылы бес қашықтағы IP мекенжайына бір-бір пакет жібереді. Қанша жаңа ARP сұрауы қажет?"
            },
            new("A router receives a unicast IPv4 packet with TTL 4. After this router and one more router forward it, what TTL does the destination receive?", "2", "two")
            {
                Russian = "Маршрутизатор получает одноадресный пакет IPv4 с TTL 4. Его пересылают этот и ещё один маршрутизатор. С каким TTL пакет придёт к получателю?",
                Kazakh = "Маршрутизатор TTL мәні 4 болатын IPv4 пакетін алады. Оны осы және тағы бір маршрутизатор өткізеді. Пакет алушыға қандай TTL мәнімен жетеді?"
            },
            new("Two /26 subnets begin at 198.51.100.0 and 198.51.100.64. Give the single CIDR prefix covering exactly those two subnets.", "198.51.100.0/25")
            {
                Russian = "Две подсети /26 начинаются с 198.51.100.0 и 198.51.100.64. Какой один префикс CIDR охватывает ровно эти две подсети?",
                Kazakh = "Екі /26 ішкі желісі 198.51.100.0 және 198.51.100.64 мекенжайларынан басталады. Тек осы екеуін қамтитын жалғыз CIDR префиксі қандай?"
            }
        ],
        [2] = [
            new("One core uses round robin with a 2 ms quantum. A, B, C arrive together in that order and need 5, 3, 1 ms of CPU. With no overhead, at what time does B finish?", "8", "8 ms", "8 мс")
            {
                Russian = "На одном ядре квант равен 2 мс. A, B, C одновременно встают в очередь в этом порядке. Им нужно 5, 3 и 1 мс процессорного времени. В какой момент завершится B при циклическом обслуживании без накладных расходов?",
                Kazakh = "Бір ядрода уақыт кванты 2 мс. A, B, C бір мезетте осы ретпен кезекке тұрады. Оларға тиісінше 5, 3 және 1 мс процессор уақыты керек. Қосымша шығынсыз айналмалы жоспарлауда B қай мезетте аяқталады?"
            },
            new("Using FIFO with three initially empty page frames, how many faults occur for references A, B, C, A, D, A?", "5", "five")
            {
                Russian = "При FIFO три страничных кадра изначально пусты. Сколько страничных промахов вызовет последовательность A, B, C, A, D, A?",
                Kazakh = "FIFO әдісінде бастапқыда үш бет кадры бос. A, B, C, A, D, A тізбегінде қажет бет неше рет жадта болмайды?"
            },
            new("Using LRU with three empty frames, references arrive A, B, C, A, D, B. How many page faults occur?", "5", "five")
            {
                Russian = "При LRU три кадра пусты. Обращения идут в порядке A, B, C, A, D, B. Сколько будет страничных промахов?",
                Kazakh = "LRU әдісінде үш кадр бос. Беттер A, B, C, A, D, B ретімен сұралады. Қажет бет неше рет жадта болмайды?"
            },
            new("A process needs 11 ms of CPU. Its turnaround time is 24 ms and it spent 5 ms blocked on I/O. With zero overhead, how many ms was it ready but waiting?", "8", "8 ms", "8 мс")
            {
                Russian = "От поступления до завершения процесса прошло 24 мс. Из них 11 мс заняли вычисления и 5 мс — ожидание ввода-вывода. Сколько мс готовый процесс ждал процессора без накладных расходов?",
                Kazakh = "Процесс келгеннен аяқталғанға дейін 24 мс өтті. Ол 11 мс есептеу жасады және 5 мс енгізу-шығаруды күтті. Қосымша шығын болмаса, дайын процесс процессорды қанша мс күтті?"
            },
            new("Nonpreemptive shortest-job-first runs one core. A arrives at t=0 needing 5 ms; B at t=1 needing 4; C at t=2 needing 1. How long does B wait before first running?", "5", "5 ms", "5 мс")
            {
                Russian = "Одно ядро выбирает кратчайшую задачу без вытеснения. A приходит в момент 0 и требует 5 мс, B в момент 1 требует 4 мс, C в момент 2 требует 1 мс. Сколько мс ждёт B до первого запуска?",
                Kazakh = "Бір ядро ең қысқа тапсырманы таңдап, оны үзбей аяқтайды. A 0-мс мезетінде келіп 5 мс, B 1-мс мезетінде келіп 4 мс, C 2-мс мезетінде келіп 1 мс сұрайды. B алғаш орындалғанша қанша мс күтеді?"
            },
            new("With 4 KiB pages and zero-based page numbers, virtual page 2 maps to physical frame 5. Give the decimal physical byte address for virtual address 8200.", "20488", "20,488")
            {
                Russian = "Размер страницы 4 КиБ, нумерация с нуля. Виртуальная страница 2 отображается на физический кадр 5. Какой физический адрес в байтах соответствует виртуальному адресу 8200? Ответьте десятичным числом.",
                Kazakh = "Бет өлшемі 4 КиБ, нөмірлеу нөлден басталады. 2-виртуалды бет 5-физикалық кадрға сәйкес келеді. 8200 виртуалды мекенжайының физикалық байттық мекенжайын ондық санмен көрсетіңіз."
            },
            new("A parent shares six writable pages with a child after fork using copy-on-write. The child writes pages 1, 1, 3 and 5; the parent only reads. How many additional physical pages are needed?", "3", "three")
            {
                Russian = "После fork родитель и потомок совместно используют шесть доступных для записи страниц с копированием при записи. Потомок пишет в страницы 1, 1, 3 и 5. Родитель только читает. Сколько дополнительных физических страниц потребуется?",
                Kazakh = "fork операциясынан кейін ата-ана мен еншілес процесс алты бетті ортақ пайдаланады. Көшірме жазу кезінде ғана жасалады. Еншілес процесс 1, 1, 3 және 5-беттерге жазады, ата-ана тек оқиды. Қанша қосымша физикалық бет керек?"
            },
            new("A counting semaphore starts at 2. Four threads each acquire once before any releases. After one holder releases and one waiter resumes, how many threads are still waiting?", "1", "one")
            {
                Russian = "Начальное значение счётного семафора равно 2. Четыре потока запрашивают по одному разрешению до первого освобождения. Затем один поток освобождает разрешение, и один ожидающий продолжает работу. Сколько потоков ещё ждут?",
                Kazakh = "Семафордың бастапқы мәні 2. Төрт ағынның әрқайсысы бір рұқсат сұрайды. Кейін бір ағын рұқсатты босатып, кезектегі бір ағын жұмысын жалғастырады. Қанша ағын әлі күтіп тұр?"
            },
            new("A has 2 ms CPU, then 5 ms I/O, then 1 ms CPU. B needs 4 ms CPU and is ready at time 0. A runs first on one core, and I/O overlaps B. How many ms is the core idle before both finish?", "1", "1 ms", "1 мс")
            {
                Russian = "На одном ядре A сначала работает 2 мс, ждёт ввод-вывод 5 мс, затем работает 1 мс. B готов с момента 0 и требует 4 мс. A запускается первым, а B работает во время ввода-вывода. Сколько мс ядро простаивает до завершения обоих?",
                Kazakh = "Бір ядрода A алдымен 2 мс жұмыс істейді, 5 мс енгізу-шығаруды күтеді, кейін тағы 1 мс жұмыс істейді. B басынан дайын және оған 4 мс керек. A бірінші бастайды, B енгізу-шығару кезінде жұмыс істейді. Екеуі де аяқталғанша ядро қанша мс бос тұрады?"
            },
            new("A mutex sequence is A locks X, B locks Y, A waits for Y, B waits for X. If both threads must acquire X before Y, which necessary deadlock condition does this rule eliminate?", "circular wait", "circular waiting", "круговое ожидание", "айналмалы күту")
            {
                Russian = "A захватывает X, B захватывает Y, затем A ждёт Y, а B ждёт X. Если обязать оба потока брать X перед Y, какое необходимое условие взаимной блокировки исчезнет?",
                Kazakh = "A ағыны X құлпын, B ағыны Y құлпын алады. Кейін A ағыны Y құлпын, ал B ағыны X құлпын күтеді. Екеуі де алдымен X, содан кейін Y алуға міндетті болса, тұйықталудың қандай қажетті шарты жойылады?",
                RussianAnswer = "циклическое ожидание", KazakhAnswer = "циклдік күту"
            }
        ],
        [3] = [
            new("Trace C#: int s=0; for(int i=1;i<=7;i++){ if(i%3==0) continue; s+=i; } What is s?", "19", "nineteen")
            {
                Russian = "Проследите выполнение кода C#: int s=0; for(int i=1;i<=7;i++){ if(i%3==0) continue; s+=i; } Чему равно s после цикла?",
                Kazakh = "C# кодын қадам бойынша қарастырыңыз: int s=0; for(int i=1;i<=7;i++){ if(i%3==0) continue; s+=i; } Циклден кейін s мәні қандай?"
            },
            new("Trace C#: int n=25,k=0; while(n>1){ n/=2; k+=n%2; } What is k?", "2", "two")
            {
                Russian = "Проследите выполнение кода C#: int n=25,k=0; while(n>1){ n/=2; k+=n%2; } Чему равно k после цикла?",
                Kazakh = "C# кодын қадам бойынша қарастырыңыз: int n=25,k=0; while(n>1){ n/=2; k+=n%2; } Циклден кейін k мәні қандай?"
            },
            new("Trace C#: int s=0; for(int i=1;i<=4;i++) for(int j=0;j<i;j++) if((i+j)%2==0) s++; What is s?", "4", "four")
            {
                Russian = "Проследите выполнение кода C#: int s=0; for(int i=1;i<=4;i++) for(int j=0;j<i;j++) if((i+j)%2==0) s++; Чему равно s после цикла?",
                Kazakh = "C# кодын қадам бойынша қарастырыңыз: int s=0; for(int i=1;i<=4;i++) for(int j=0;j<i;j++) if((i+j)%2==0) s++; Циклден кейін s мәні қандай?"
            },
            new("Trace C#: int i=0,s=0; while(i++<4){ if(i==2) continue; s+=i; } What is s+i after the loop?", "13", "thirteen")
            {
                Russian = "Проследите выполнение кода C#: int i=0,s=0; while(i++<4){ if(i==2) continue; s+=i; } Чему равно s+i после цикла?",
                Kazakh = "C# кодын қадам бойынша қарастырыңыз: int i=0,s=0; while(i++<4){ if(i==2) continue; s+=i; } Циклден кейін s+i мәні қандай?"
            },
            new("Trace C#: int n=3,k=0; do { k+=n; n-=2; } while(n>=0); What is k*n?", "-4", "minus four")
            {
                Russian = "Проследите выполнение кода C#: int n=3,k=0; do { k+=n; n-=2; } while(n>=0); Чему равно k*n после цикла?",
                Kazakh = "C# кодын қадам бойынша қарастырыңыз: int n=3,k=0; do { k+=n; n-=2; } while(n>=0); Циклден кейін k*n мәні қандай?"
            },
            new("Trace C#: int s=0; for(int i=1;i<=3;i++){ for(int j=1;j<=4;j++){ if(j>i) break; s+=j; } } What is s?", "10", "ten")
            {
                Russian = "Проследите выполнение кода C#: int s=0; for(int i=1;i<=3;i++){ for(int j=1;j<=4;j++){ if(j>i) break; s+=j; } } Чему равно s после цикла?",
                Kazakh = "C# кодын қадам бойынша қарастырыңыз: int s=0; for(int i=1;i<=3;i++){ for(int j=1;j<=4;j++){ if(j>i) break; s+=j; } } Циклден кейін s мәні қандай?"
            },
            new("Trace C#: int x=1,k=0; while(x<20){ x=2*x+1; k++; } What is x-k?", "27", "twenty-seven")
            {
                Russian = "Проследите выполнение кода C#: int x=1,k=0; while(x<20){ x=2*x+1; k++; } Чему равно x-k после цикла?",
                Kazakh = "C# кодын қадам бойынша қарастырыңыз: int x=1,k=0; while(x<20){ x=2*x+1; k++; } Циклден кейін x-k мәні қандай?"
            },
            new("Trace C#: int s=0; for(int i=16;i>0;i/=2){ if(i==4) continue; s+=i; } What is s?", "27", "twenty-seven")
            {
                Russian = "Проследите выполнение кода C#: int s=0; for(int i=16;i>0;i/=2){ if(i==4) continue; s+=i; } Чему равно s после цикла?",
                Kazakh = "C# кодын қадам бойынша қарастырыңыз: int s=0; for(int i=16;i>0;i/=2){ if(i==4) continue; s+=i; } Циклден кейін s мәні қандай?"
            },
            new("Trace C#: int n=1234,s=0; while(n>0){ s=s*10+n%10; n/=10; } What is s%100?", "21", "twenty-one")
            {
                Russian = "Проследите выполнение кода C#: int n=1234,s=0; while(n>0){ s=s*10+n%10; n/=10; } Чему равно s%100 после цикла?",
                Kazakh = "C# кодын қадам бойынша қарастырыңыз: int n=1234,s=0; while(n>0){ s=s*10+n%10; n/=10; } Циклден кейін s%100 мәні қандай?"
            },
            new("Trace C#: int s=0; for(int i=0;i<5;i++){ if(i==3) break; s+=i*i; } What is s?", "5", "five")
            {
                Russian = "Проследите выполнение кода C#: int s=0; for(int i=0;i<5;i++){ if(i==3) break; s+=i*i; } Чему равно s после цикла?",
                Kazakh = "C# кодын қадам бойынша қарастырыңыз: int s=0; for(int i=0;i<5;i++){ if(i==3) break; s+=i*i; } Циклден кейін s мәні қандай?"
            }
        ]
    };

    private static readonly Dictionary<int, PracticeCard[]> Challenges = new()
    {
        [1] = [
            new("Alex says remote IP and first-hop MAC identify the same interface. Host .10 sends to a remote host through gateway .1. The host, gateway and remote host have MAC labels A, B and C respectively. Which MAC label appears in the first frame's destination field?", "B")
            {
                Russian = "Алекс думает, что конечный IP и MAC первого перехода указывают на один интерфейс. Хост .10 отправляет пакет через шлюз .1 удалённому хосту. Их MAC-адреса соответственно A (хост), B (шлюз) и C (получатель). Какой MAC указан получателем первого кадра?",
                Kazakh = "Алекс соңғы IP мен бірінші өтудің MAC мекенжайы бір интерфейсті көрсетеді деп ойлайды. .10 хосты .1 шлюзі арқылы қашықтағы хостқа пакет жібереді. Жіберушінің, шлюздің және алушының MAC белгілері тиісінше A, B және C. Бірінші кадрдың алушы өрісінде қай белгі тұрады?"
            },
            new("Alex expects both destination addresses to change at every hop. On H → R1 → R2 → S, with no NAT or tunneling, how many distinct destination IPv4 addresses appear across the three data frames carrying one packet?", "1", "one")
            {
                Russian = "Алекс ожидает, что оба адреса назначения меняются на каждом переходе. По пути H → R1 → R2 → S один пакет передаётся в трёх кадрах без NAT и туннелей. Сколько разных IPv4-адресов назначения встретится в этих кадрах?",
                Kazakh = "Алекс әр өтуде алушының екі мекенжайы да өзгереді деп ойлайды. Бір пакет H → R1 → R2 → S жолында NAT пен туннельсіз үш кадр арқылы өтеді. Кадрларда алушының неше түрлі IPv4 мекенжайы кездеседі?"
            },
            new("Alex says keeping the destination IP also preserves the destination MAC. One packet crosses three routers over four Ethernet links with distinct interface MACs. How many distinct destination MACs appear on those links?", "4", "four")
            {
                Russian = "Алекс считает, что при сохранении IP назначения сохраняется и MAC назначения. Пакет проходит через три маршрутизатора по четырём Ethernet-сегментам. У всех интерфейсов разные MAC. Сколько разных MAC назначения появится?",
                Kazakh = "Алекс алушының IP мекенжайы сақталса, MAC мекенжайы да сақталады деп ойлайды. Пакет үш маршрутизатор мен төрт Ethernet бөлігі арқылы өтеді. Интерфейстердің MAC мекенжайлары әртүрлі. Алушының неше түрлі MAC мекенжайы кездеседі?"
            }
        ],
        [2] = [
            new("Alex says two running apps require two cores. One core alternates A and B, both ready at t=0, with a 2 ms quantum. A needs 4 ms, B needs 3; A goes first. At what time does B finish without overhead?", "7", "7 ms", "7 мс")
            {
                Russian = "Алекс считает, что двум приложениям нужны два ядра. На одном ядре A и B готовы с момента 0 и чередуются с квантом 2 мс. Для A нужно 4 мс, для B — 3 мс. A идёт первым. В какой момент завершится B без накладных расходов?",
                Kazakh = "Алекс екі қолданбаға екі ядро керек деп ойлайды. A мен B басынан дайын және бір ядрода 2 мс квантпен кезектеседі. A үшін 4 мс, B үшін 3 мс қажет. A бірінші орындалады. Қосымша шығын болмаса, B қай мезетте аяқталады?"
            },
            new("Alex thinks three CPU-bound apps must own three cores. On one core, each needs 6 ms of CPU. With no overhead and no idle time, how many ms elapse until all finish?", "18", "18 ms", "18 мс")
            {
                Russian = "Алекс считает, что трём вычислительным приложениям нужны три ядра. На одном ядре каждому требуется 6 мс процессорного времени. За сколько мс завершатся все три без простоев и накладных расходов?",
                Kazakh = "Алекс үш есептеу қолданбасына үш ядро керек деп ойлайды. Бір ядрода әр қолданбаға 6 мс процессор уақыты қажет. Бос тұру мен қосымша шығын болмаса, үшеуі қанша мс ішінде аяқталады?"
            },
            new("Alex infers separate cores from overlapping app lifetimes. A runs 2 ms, blocks 4 ms, then runs 2 ms. During the block B runs 3 ms and finishes. On one core, how many ms is the CPU busy from start to finish?", "7", "7 ms", "7 мс")
            {
                Russian = "Алекс видит, что приложения открыты одновременно, и решает, что у них разные ядра. A работает 2 мс, блокируется на 4 мс, затем работает 2 мс. Пока A заблокирован, B работает 3 мс и завершается. Сколько мс единственное ядро занято работой?",
                Kazakh = "Алекс екі қолданба қатар ашық болса, олардың ядролары бөлек деп ойлайды. A 2 мс жұмыс істеп, 4 мс күтеді, кейін тағы 2 мс жұмыс істейді. A күткенде B 3 мс жұмыс істеп аяқталады. Бір ядро барлығы қанша мс жұмыс істейді?"
            }
        ],
        [3] = [
            new("Alex predicts ten body entries because the bound is 10. Trace for(int i=1;i<10;i=2*i+1). How many times is the body entered?", "3", "three")
            {
                Russian = "Алекс ожидает десять повторений, поскольку предел равен 10. В цикле for(int i=1;i<10;i=2*i+1) сколько раз выполнится тело?",
                Kazakh = "Алекс шек 10 болғандықтан цикл он рет қайталанады деп ойлайды. for(int i=1;i<10;i=2*i+1) циклінің денесі неше рет орындалады?"
            },
            new("Alex predicts ten additions. In for(int i=0;i<10;i++){ if(i%2==0) continue; if(i>6) break; sum+=i; }, how many additions execute?", "3", "three")
            {
                Russian = "Алекс ожидает десять сложений. Сколько сложений выполнит цикл for(int i=0;i<10;i++){ if(i%2==0) continue; if(i>6) break; sum+=i; }?",
                Kazakh = "Алекс он рет қосылады деп ойлайды. for(int i=0;i<10;i++){ if(i%2==0) continue; if(i>6) break; sum+=i; } циклінде қосу амалы неше рет орындалады?"
            },
            new("Alex predicts ten inner body entries per outer pass. For i=1 through 3 inclusive, each inner loop is for(int j=i;j<10;j+=3). How many inner entries occur in total?", "9", "nine")
            {
                Russian = "Алекс ожидает десять повторений внутреннего цикла на каждом внешнем шаге. При i от 1 до 3 включительно внутренний цикл имеет вид for(int j=i;j<10;j+=3). Сколько всего раз выполнится его тело?",
                Kazakh = "Алекс сыртқы циклдің әр қадамында ішкі цикл он рет орындалады деп ойлайды. i мәні 1-ден 3-ке дейін, 3-ті қоса алғанда, өзгереді. Ішкі цикл — for(int j=i;j<10;j+=3). Оның денесі барлығы неше рет орындалады?"
            }
        ]
    };

    public static IEnumerable<PracticeCard> Cards(int topic, bool challenge) =>
        (challenge ? Challenges : Banks).GetValueOrDefault(topic) ?? [];

    // Stored English question text is the stable key for grading and repeat detection.
    public static string DisplayQuestion(TeachingSession session, PracticeCard card)
    {
        var question = session.Language switch
        {
            "ru" => card.Russian ?? card.Question,
            "kk" => card.Kazakh ?? card.Question,
            _ => card.Question
        };
        var cue = (session.Persona, session.Language) switch
        {
            ("Curious kid", "ru") => "Почему получается именно так? Помоги мне посчитать.",
            ("Curious kid", "kk") => "Неге бұлай болады? Бірге қадамдап көрейікші.",
            ("Curious kid", _) => "Why does it work that way? Help me work it out.",
            ("Skeptical interviewer", "ru") => "Проверьте граничные условия. Какой точный ответ следует из условия?",
            ("Skeptical interviewer", "kk") => "Шектік жағдайларды тексеріңіз. Берілген шарттан қандай нақты жауап шығады?",
            ("Skeptical interviewer", _) => "Check the boundary conditions. What exact answer follows from the facts?",
            (_, "ru") => "Давай разберём пример вместе. Запиши свой короткий ответ.",
            (_, "kk") => "Мысалды бірге талдап көрейік. Қысқа жауабыңды жаз.",
            _ => "Let's work through this example together. Give me your short answer."
        };
        return $"{question} {cue}";
    }

    public static string DisplayMessage(TeachingSession session, ChatMessage message)
    {
        if (message.Source != Source) return message.Content;
        var card = message.PracticeCardJson is string snapshot ? JsonSerializer.Deserialize<PracticeCard>(snapshot)
            : Cards(session.TopicId, false).Concat(Cards(session.TopicId, true))
            .FirstOrDefault(c => c.Question == message.Content);
        return card == null ? message.Content : DisplayQuestion(session, card);
    }

    public static PracticeCard? Next(TeachingSession s, IEnumerable<string> history, bool challenge)
    {
        var asked = s.Messages.Where(m => m.Speaker == "Alex").Select(m => m.Content).ToHashSet();
        asked.UnionWith(history);
        var unused = Cards(s.TopicId, challenge).Where(c => !asked.Contains(c.Question)).ToArray();
        if (unused.Length > 0) return unused[Random.Shared.Next(unused.Length)];
        if (s.TopicId is < 1 or > 6) return null;
        for (int sequence = asked.Count; ; sequence++)
        {
            var card = PracticeVariants.Create(s.TopicId, challenge, sequence);
            if (!asked.Contains(card.Question)) return card;
        }
    }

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
            var message = messages[i];
            if (message.Source != Source) continue;
            var card = message.PracticeCardJson is string snapshot
                ? JsonSerializer.Deserialize<PracticeCard>(snapshot) : cards.GetValueOrDefault(message.Content);
            if (card == null) continue;
            var reply = messages.ElementAtOrDefault(i + 1);
            rows.Add((card, reply?.Speaker == "You" ? reply.Content : null));
        }
        return rows;
    }

    public static Assessment Grade(TeachingSession s)
    {
        var correct = Review(s).Count(row => row.Response != null && row.Card.Accepts(row.Response, s.Language));
        return new Assessment
        {
            PracticePercent = 100 * correct / Length,
            Summary = s.Language switch
            {
                "ru" => $"Верных ответов: {correct} из {Length}. За каждый верный ответ начисляется 20 баллов, за пропущенный — 0.",
                "kk" => $"{Length} сұрақтың {correct} жауабы дұрыс. Әр дұрыс жауапқа 20 ұпай, өткізіп алған сұраққа 0 ұпай беріледі.",
                _ => $"{correct} of {Length} correct. Each check is worth 20 points. Skipped and unfinished checks earn zero."
            }
        };
    }
}
