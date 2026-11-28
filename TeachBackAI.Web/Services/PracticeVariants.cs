using System.Globalization;

namespace TeachBackAI.Web.Services;

internal static class PracticeVariants
{
    // Generate from actual problem data. Persist the complete card when it is issued
    // so future template edits cannot change a saved question or its answer key.
    public static PracticeCard Create(int topic, bool challenge, int sequence)
    {
        int kind = sequence % 3;
        long n = 2L + sequence / 3;
        long k = 2 + sequence % 7;
        PracticeCard Card(long answer, string en, string ru, string kk)
        {
            string[] units = (topic, challenge, kind) switch
            {
                (2, true, _) or (2, false, 0 or 1) => ["ms", "мс"],
                (2, false, 2) => ["KiB", "КиБ"],
                (4, false, 2) => ["cm", "см"],
                (5, true, 0) => ["m", "м", "meters", "metres"],
                (5, false, 1) => ["N", "Н", "newtons"],
                (5, _, _) => ["m/s", "м/с"],
                (6, true, 1) => ["g", "г", "grams"],
                (6, true, _) or (6, false, 0 or 1) => ["mol", "moles", "моль"],
                (1, false, 1 or 2) => ["bytes", "байт"],
                _ => []
            };
            string value = answer.ToString(CultureInfo.InvariantCulture);
            return new(en, value, units.Select(u => $"{value} {u}").ToArray()) { Russian = ru, Kazakh = kk };
        }

        if (challenge)
        {
            return topic switch
            {
                1 => Card(n, $"Alex thinks switches rewrite the destination MAC. A route crosses {n} routers and {k} switches on Ethernet. How many routers replace the destination MAC?",
                    $"Алекс думает, что коммутаторы меняют MAC назначения. Путь Ethernet проходит через {n} маршрутизаторов и {k} коммутаторов. Сколько раз маршрутизаторы заменят MAC назначения?",
                    $"Алекс коммутатор алушының MAC мекенжайын өзгертеді деп ойлайды. Ethernet жолында {n} маршрутизатор және {k} коммутатор бар. Маршрутизаторлар алушының MAC мекенжайын неше рет өзгертеді?"),
                2 => Card(n*k, $"Alex thinks each app needs a core. On one core {k} apps each need {n} ms. With no idle time or overhead, when do all finish (ms)?",
                    $"Алекс думает, что каждому приложению нужно своё ядро. На одном ядре {k} приложениям нужно по {n} мс. За сколько мс они завершатся без простоев и потерь?",
                    $"Алекс әр қолданбаға жеке ядро керек деп ойлайды. Бір ядрода {k} қолданбаның әрқайсысына {n} мс керек. Бос тұру мен шығын болмаса, барлығы қанша мс ішінде аяқталады?"),
                3 => Card(k, $"Alex predicts ten iterations. Count the iterations of for(int i={n}; i<{n+k*2}; i+=2).",
                    $"Алекс ожидает десять повторений. Сколько раз выполнится тело for(int i={n}; i<{n+k*2}; i+=2)?",
                    $"Алекс он қайталау болады деп ойлайды. for(int i={n}; i<{n+k*2}; i+=2) денесі неше рет орындалады?"),
                4 when kind == 1 => Card(k, $"Alex assumes y is proportional to x. For y = {n}x + {k}, what is y when x is zero?",
                    $"Алекс считает, что y пропорционален x. Для y = {n}x + {k} найдите y при x = 0.",
                    $"Алекс y шамасы x-ке тура пропорционал дейді. y = {n}x + {k} болса, x = 0 кезінде y неге тең?"),
                4 when kind == 2 => Card(n, $"A bike rental costs {k} upfront plus {n} per hour. Alex doubles the first-hour price for two hours. How much does the second hour actually add?",
                    $"Прокат стоит {k} за оформление и {n} за час. Алекс удваивает цену первого часа. Сколько на самом деле добавляет второй час?",
                    $"Велосипедті жалға алудың бастапқы ақысы {k}, әр сағаты {n}. Алекс бірінші сағаттың бағасын екі еселейді. Екінші сағат бағаға қанша қосады?"),
                4 => Card(2*n+k, $"Alex doubles the entire fare when distance doubles. The fare is {k} plus 1 per km. What is the fare for twice a {n} km trip?",
                    $"Алекс удваивает весь тариф при удвоении пути. Поездка стоит {k} плюс 1 за км. Сколько стоит путь вдвое длиннее {n} км?",
                    $"Алекс жол екі есе ұзарса, бүкіл ақы екі еселенеді дейді. Бастапқы ақы {k}, әр км үшін тағы 1 қосылады. {n} км жолды екі есе ұзартқанда ақы қанша болады?"),
                5 when kind == 1 => Card(n, $"Alex says an object stops if the net force vanishes. It is moving at {n} m/s when the force becomes zero. What is its speed after {k} s?",
                    $"Алекс считает, что при нулевой равнодействующей тело остановится. В момент исчезновения силы скорость равна {n} м/с. Какова скорость через {k} с?",
                    $"Алекс қорытқы күш нөл болса, дене тоқтайды дейді. Күш нөл болған сәтте жылдамдық {n} м/с. {k} с кейін жылдамдық қанша м/с?"),
                5 when kind == 2 => Card(n, $"A puck covers {n*k} m in {k} s with zero acceleration. Alex calls it stationary. What constant speed in m/s explains the observation?",
                    $"Шайба прошла {n*k} м за {k} с без ускорения. Алекс считает, что она неподвижна. Какова её постоянная скорость в м/с?",
                    $"Шайба үдеусіз {k} с ішінде {n*k} м жүрді. Алекс оны тыныш тұр дейді. Тұрақты жылдамдығы қанша м/с?"),
                5 => Card(n*k, $"Alex says zero acceleration means no movement. A cart travels at {k} m/s with zero acceleration for {n} s. How far does it travel (m)?",
                    $"Алекс считает, что без ускорения нет движения. Тележка едет {n} с со скоростью {k} м/с без ускорения. Какой путь она проходит в метрах?",
                    $"Алекс үдеу нөл болса, дене қозғалмайды дейді. Арба {n} с бойы {k} м/с жылдамдықпен үдеусіз қозғалады. Қанша метр жол жүреді?"),
                6 when kind == 1 => Card(18*n, $"Alex chooses equal masses to get equal molecule counts. For {n} mol of CO₂, what mass of water in grams contains the same number of molecules? Use 18 g/mol for water.",
                    $"Алекс выбирает равные массы для равного числа молекул. Какая масса воды в граммах содержит столько же молекул, сколько {n} моль CO₂? Для воды используйте 18 г/моль.",
                    $"Алекс молекула санын теңестіру үшін бірдей масса алады. {n} моль CO₂ құрамындағыдай молекула саны болу үшін қанша грамм су керек? Су үшін 18 г/моль алыңыз."),
                6 when kind == 2 => Card(2*n, $"Alex predicts equal molecule counts in equal masses of two gases. Both samples weigh {32*n} g. Gas A has molar mass 16 g/mol and B has 32 g/mol. How many moles of A are present?",
                    $"Алекс ожидает равное число молекул в равных массах. Образцы A и B весят по {32*n} г. Молярные массы равны 16 и 32 г/моль соответственно. Сколько молей A взято?",
                    $"Алекс массалар тең болса, молекула саны да тең дейді. A және B үлгілерінің массасы {32*n} г-нан, молярлық массалары тиісінше 16 және 32 г/моль. A мөлшері қанша моль?"),
                6 => Card(n, $"Alex expects equal masses to contain equal numbers of molecules. Each sample weighs {44*n} g. One is water (18 g/mol), the other CO₂ (44 g/mol). How many moles of CO₂ are there?",
                    $"Алекс считает, что при равной массе число молекул одинаково. Образцы воды (18 г/моль) и CO₂ (44 г/моль) весят по {44*n} г. Сколько молей CO₂ в образце?",
                    $"Алекс массалары тең үлгілердегі молекула саны тең дейді. Су (18 г/моль) мен CO₂ (44 г/моль) үлгілерінің әрқайсысы {44*n} г. CO₂ мөлшері қанша моль?"),
                _ => throw new ArgumentOutOfRangeException(nameof(topic))
            };
        }

        return (topic, kind) switch
        {
            (1, 0) => Card(n*k, $"{n} hosts each resolve {k} distinct local peers once. With empty caches, how many ARP requests in total?", $"{n} узлов запрашивают MAC для {k} разных соседей каждый. Кэши пусты. Сколько всего запросов ARP?", $"{n} хосттың әрқайсысы {k} жергілікті көршінің MAC мекенжайын бір рет сұрайды. Кэштер бос. Барлығы қанша ARP сұрауы жіберіледі?"),
            (1, 1) => Card(n*4, $"{n} IPv4 addresses are stored without padding. How many bytes do their address fields occupy?", $"Без выравнивания хранятся {n} адресов IPv4. Сколько байтов занимают поля адресов?", $"{n} IPv4 мекенжайы қосымша бос орынсыз сақталды. Олар қанша байт алады?"),
            (1, _) => Card(n*6, $"A switch stores {n} Ethernet MAC addresses. Ignoring metadata, how many bytes hold the addresses?", $"Коммутатор хранит {n} MAC-адресов Ethernet. Сколько байтов занимают сами адреса?", $"Коммутатор {n} Ethernet MAC мекенжайын сақтайды. Мекенжайлардың өзі қанша байт алады?"),
            (2, 0) => Card(n*k, $"{n} ready threads share one core. Each runs for one {k} ms quantum. When does the first round finish (ms), ignoring overhead?", $"{n} готовых потоков получают по одному кванту {k} мс на одном ядре. Сколько мс занимает первый круг без потерь?", $"Бір ядрода {n} дайын ағын әрқайсысы {k} мс квант алады. Шығынсыз бірінші айналым қанша мс созылады?"),
            (2, 1) => Card(n, $"A process finishes in {n+9} ms, spending 6 ms running and 3 ms blocked. How many ms was it ready and waiting?", $"Процесс завершился за {n+9} мс, работал 6 мс и был заблокирован 3 мс. Сколько мс он ожидал в состоянии готовности?", $"Процесс {n+9} мс ішінде аяқталды, 6 мс жұмыс істеді, 3 мс бұғатталды. Дайын күйде қанша мс күтті?"),
            (2, _) => Card(n*4, $"A process occupies {n} full 4 KiB pages. How many KiB are allocated?", $"Процесс занимает {n} целых страниц по 4 КиБ. Сколько КиБ выделено?", $"Процесс көлемі 4 КиБ болатын {n} толық бетті алады. Қанша КиБ бөлінді?"),
            (3, 0) => Card(n*k, $"Trace int x=0; for(int i=0;i<{n};i++) x+={k}; What is x?", $"Выполните int x=0; for(int i=0;i<{n};i++) x+={k}; Чему равен x?", $"int x=0; for(int i=0;i<{n};i++) x+={k}; орындалғанда x неге тең?"),
            (3, 1) => Card(n, $"Trace for(int i={2*n};i>0;i-=2). How many iterations run?", $"Сколько итераций выполнит for(int i={2*n};i>0;i-=2)?", $"for(int i={2*n};i>0;i-=2) циклі неше рет орындалады?"),
            (3, _) => Card(n-1, $"A loop visits 1 through {n} inclusive and skips only 2. How many values does it print?", $"Цикл перебирает числа от 1 до {n} включительно и пропускает только 2. Сколько чисел он выведет?", $"Цикл 1-ден {n} санына дейінгі сандарды қарап, тек 2 санын өткізіп жібереді. Неше сан шығарады?"),
            (4, 0) => Card(n, $"Solve {k}x + 5 = {k*n+5}. What is x?", $"Решите {k}x + 5 = {k*n+5}. Чему равен x?", $"{k}x + 5 = {k*n+5} теңдеуінде x неге тең?"),
            (4, 1) => Card(n+2*k, $"An arithmetic sequence starts at {n} and increases by {k} each step. What is its third term?", $"Арифметическая прогрессия начинается с {n}, разность равна {k}. Чему равен третий член?", $"Арифметикалық прогрессияның бірінші мүшесі {n}, айырымы {k}. Үшінші мүшесі неге тең?"),
            (4, _) => Card(2*(n+k), $"A rectangle has sides {n} cm and {k} cm. Find its perimeter in cm.", $"Стороны прямоугольника равны {n} см и {k} см. Найдите периметр в см.", $"Тіктөртбұрыштың қабырғалары {n} см және {k} см. Периметрі қанша см?"),
            (5, 0) => Card(n+k*3, $"A cart starts at {n} m/s and accelerates at {k} m/s² for 3 s in the same direction. Find its final speed in m/s.", $"Тележка движется со скоростью {n} м/с и 3 с ускоряется на {k} м/с² по ходу движения. Какова конечная скорость в м/с?", $"Арба {n} м/с жылдамдықпен қозғалып, сол бағытта 3 с бойы {k} м/с² үдеумен жүрді. Соңғы жылдамдығы қанша м/с?"),
            (5, 1) => Card(n*k, $"A {n} kg cart experiences a net force giving it acceleration {k} m/s². Find the net force in newtons.", $"Тележка массой {n} кг движется с ускорением {k} м/с². Чему равна равнодействующая сила в ньютонах?", $"Массасы {n} кг арбаның үдеуі {k} м/с². Қорытқы күш қанша ньютон?"),
            (5, _) => Card(n, $"A cyclist covers {n*k} m in {k} s. What is the average speed in m/s?", $"Велосипедист проехал {n*k} м за {k} с. Какова средняя скорость в м/с?", $"Велосипедші {k} с ішінде {n*k} м жүрді. Орташа жылдамдығы қанша м/с?"),
            (6, 0) => Card(n, $"A water sample weighs {18*n} g. Using 18 g/mol, find its amount in moles.", $"Масса образца воды {18*n} г. При молярной массе 18 г/моль найдите количество вещества в молях.", $"Су үлгісінің массасы {18*n} г. Молярлық масса 18 г/моль болса, зат мөлшері қанша моль?"),
            (6, 1) => Card(n*k, $"A sugar solution has concentration {k} mol/L and volume {n} L. How many moles of sugar does it contain?", $"Концентрация раствора сахара {k} моль/л, объём {n} л. Сколько молей сахара в растворе?", $"Қант ерітіндісінің концентрациясы {k} моль/л, көлемі {n} л. Ерітіндіде қанша моль қант бар?"),
            (6, _) => Card(2*n, $"A diagram shows {n} water molecules. How many hydrogen atoms should be drawn?", $"На схеме {n} молекул воды. Сколько атомов водорода нужно изобразить?", $"Сызбада {n} су молекуласы бар. Қанша сутек атомын салу керек?"),
            _ => throw new ArgumentOutOfRangeException(nameof(topic))
        };
    }
}
