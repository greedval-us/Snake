using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace SnakeWords
{
    public sealed class CampaignLevelDefinition
    {
        public int Id { get; }
        public GameLanguage Language { get; }
        public int RequiredWords { get; }
        public float TickInterval { get; }
        public int LetterCount { get; }
        public int MinimumWordLength { get; }
        public int MaximumWordLength { get; }
        public int ObstacleCount { get; }
        public string Title { get; }
        public string QuoteText { get; }
        public string QuoteAuthor { get; }
        public string QuoteSource { get; }
        public string QuoteSourceUrl { get; }
        public IReadOnlyList<string> QuoteWords { get; }

        internal CampaignLevelDefinition(int id, string quoteText, string quoteAuthor, string quoteSource,
            string quoteSourceUrl, float tickInterval, int letterCount, int obstacleCount, string title,
            GameLanguage language = GameLanguage.Russian)
        {
            Id = id;
            Language = language;
            QuoteText = quoteText;
            QuoteAuthor = quoteAuthor;
            QuoteSource = quoteSource;
            QuoteSourceUrl = quoteSourceUrl;
            // Display punctuation never becomes a collectible. Keep small words, repeated
            // words and Ё: the player's goal is the actual quotation in its original order.
            string collectibleText = quoteText.ToUpperInvariant();
            if (language == GameLanguage.English)
                collectibleText = collectibleText.Replace("'", "").Replace("’", "");
            MatchCollection matches = Regex.Matches(collectibleText,
                language == GameLanguage.Russian ? "[А-ЯЁ]+" : "[A-ZÁÀÂÃÉÊÍÓÔÕÚÇÜÑ]+");
            var words = new string[matches.Count];
            int minimumLength = int.MaxValue;
            int maximumLength = 0;
            for (int i = 0; i < matches.Count; i++)
            {
                words[i] = matches[i].Value;
                minimumLength = Math.Min(minimumLength, words[i].Length);
                maximumLength = Math.Max(maximumLength, words[i].Length);
            }
            if (words.Length == 0) throw new ArgumentException("A campaign quote must contain words in its language.", nameof(quoteText));
            QuoteWords = Array.AsReadOnly(words);
            RequiredWords = words.Length;
            TickInterval = tickInterval;
            LetterCount = letterCount;
            MinimumWordLength = minimumLength;
            MaximumWordLength = maximumLength;
            ObstacleCount = obstacleCount;
            Title = title;
        }
    }

    public static class CampaignCatalog
    {
        public const int TotalLevels = 60;
        private static readonly CampaignLevelDefinition[] RussianLevels = CreateRussianLevels();
        private static readonly CampaignLevelDefinition[] EnglishLevels = CreateEnglishLevels();
        private static readonly CampaignLevelDefinition[] SpanishLevels = Translate(GameLanguage.Spanish,new string[] {
            "¿Y quiénes son los jueces?",
            "El ser humano es un misterio.",
            "La razón no basta para entender a Rusia…",
            "Vaska escucha y sigue comiendo.",
            "La brevedad es hermana del talento.",
            "Aprende a dominarte…",
            "El cofre se abría sin más.",
            "Los felices no miran el reloj.",
            "El amor vence a toda edad…",
            "¿Cómo puede hablar el corazón?",
            "Un pensamiento dicho es mentira.",
            "Blanca brilla una vela solitaria…",
            "Pero el carro sigue ahí.",
            "¡Amigos, qué hermoso es nuestro lazo!",
            "¡Helada y sol, qué día tan bello!",
            "¡Los Molchalin prosperan en el mundo!",
            "Casas nuevas y viejos prejuicios.",
            "¿Dónde se está mejor? Donde no estamos.",
            "Sirvo con gusto, pero no adulo.",
            "¿De qué se ríen? ¡De ustedes mismos!",
            "Todo en una persona debe ser bello…",
            "¡Feliz el que cree, el mundo le da calor!",
            "Para el fuerte, el débil siempre tiene la culpa…",
            "Quiero vivir para pensar y sufrir…",
            "¿A qué ruso no le gusta ir deprisa?",
            "Todas las familias felices se parecen…",
            "Tu culpa es que tengo hambre.",
            "Al inicio del otoño hay un breve instante mágico…",
            "Puedes no ser poeta, pero debes ser ciudadano.",
            "Sin sencillez, bondad y verdad no hay grandeza.",
            "Nunca te avergüences de intentar.",
            "No hacer esfuerzo es un mito.",
            "Cada prueba fallida te acerca al éxito.",
            "Acepta lo que no sabes y úsalo a tu favor.",
            "Si no soy yo, ¿quién? Si no es ahora, ¿cuándo?",
            "Has llegado muy lejos para rendirte.",
            "Ama tu trabajo y a quienes te rodean.",
            "Como podemos hacerlo, debemos hacerlo.",
            "Tú eliges.",
            "Trabaja duro, sé amable y pasarán cosas increíbles.",
            "Y la vida es improvisación.",
            "Buscar la justicia puede ser tarea diaria…",
            "El fracaso no existe.",
            "La excelencia es la respuesta más fuerte que puedes dar…",
            "Debemos trabajar y no esperar.",
            "Al actuar, vemos esperanza por todas partes.",
            "Tu tiempo es limitado…",
            "No dejes que la dificultad te detenga.",
            "Solo tienes que empezar.",
            "Halla el valor en el reto.",
            "El trabajo duro crea el cambio.",
            "No hace falta magia para cambiar el mundo…",
            "Ahora debes darte ánimos…",
            "Todo forma parte del viaje.",
            "Aprende a vivir con la vergüenza.",
            "La vida es más que la cancha.",
            "Nunca te desanimes. Nunca te frenes.",
            "El miedo nos frena.",
            "Sin trampas, sin atajos, sin quejas.",
            "Ahora es hora de dar el salto."
        });
        private static readonly CampaignLevelDefinition[] PortugueseLevels = Translate(GameLanguage.Portuguese,new string[] {
            "E quem são os juízes?",
            "O ser humano é um mistério.",
            "A razão não basta para entender a Rússia…",
            "Vaska ouve e continua comendo.",
            "A brevidade é irmã do talento.",
            "Aprenda a se controlar…",
            "O baú se abria com facilidade.",
            "Os felizes não olham o relógio.",
            "Toda idade se rende ao amor…",
            "Como pode o coração se expressar?",
            "Um pensamento dito é mentira.",
            "Brilha uma vela branca e solitária…",
            "Mas a carroça continua ali.",
            "Amigos, como é belo o nosso laço!",
            "Geada e sol, que dia lindo!",
            "Os Molchalin prosperam no mundo!",
            "Casas novas e velhos preconceitos.",
            "Onde é melhor? Onde não estamos.",
            "Sirvo com prazer, mas não bajulo.",
            "De quem vocês riem? De vocês mesmos!",
            "Tudo numa pessoa deve ser belo…",
            "Feliz quem crê, o mundo lhe dá calor!",
            "Para o forte, o fraco sempre tem culpa…",
            "Quero viver para pensar e sofrer…",
            "Que russo não gosta de correr?",
            "Todas as famílias felizes se parecem…",
            "Sua culpa é a minha fome.",
            "No início do outono há um breve tempo mágico…",
            "Você pode não ser poeta, mas deve ser cidadão.",
            "Sem simplicidade, bondade e verdade não há grandeza.",
            "Nunca tenha vergonha de tentar.",
            "Não fazer esforço é um mito.",
            "Cada teste que falha é um passo rumo ao sucesso.",
            "Aceite o que não sabe e use a seu favor.",
            "Se não eu, quem? Se não agora, quando?",
            "Você chegou longe demais para desistir.",
            "Ame seu trabalho e as pessoas ao seu redor.",
            "Se podemos fazer, temos que fazer.",
            "A escolha é sua.",
            "Trabalhe duro, seja gentil e coisas incríveis vão acontecer.",
            "E a vida é improviso.",
            "Buscar justiça pode ser uma tarefa diária…",
            "O fracasso não existe.",
            "A excelência é a resposta mais forte que você pode dar…",
            "Devemos trabalhar e não esperar.",
            "Quando agimos, há esperança em toda parte.",
            "Seu tempo é limitado…",
            "Não deixe a dificuldade parar você.",
            "É só começar.",
            "Ache coragem no desafio.",
            "O trabalho duro gera a mudança.",
            "Não precisamos de magia para mudar o mundo…",
            "Agora você precisa torcer por si…",
            "Tudo faz parte da jornada.",
            "Aprenda a viver com a vergonha.",
            "A vida é maior que a quadra.",
            "Nunca desanime. Nunca se contenha.",
            "O medo nos freia.",
            "Sem trapaças, sem atalhos, sem queixas.",
            "Agora é hora de dar o salto."
        });

        private static CampaignLevelDefinition[] Translate(GameLanguage language,string[] quotes)
        {
            var result=new CampaignLevelDefinition[TotalLevels];
            for(int i=0;i<result.Length;i++){
                var original=EnglishLevels[i];
                result[i]=Level(i+1,quotes[i],original.QuoteAuthor,
                    (language==GameLanguage.Spanish?"Traducción del juego":"Tradução do jogo"),
                    original.QuoteSourceUrl,language);
            }
            return result;
        }


        public static CampaignLevelDefinition Get(int id)
            => Get(id, L10n.Language);

        public static CampaignLevelDefinition Get(int id, GameLanguage language)
        {
            if (id < 1 || id > TotalLevels) throw new ArgumentOutOfRangeException(nameof(id));
            if(language==GameLanguage.Spanish)return SpanishLevels[id-1];
            if(language==GameLanguage.Portuguese)return PortugueseLevels[id-1];
            return language == GameLanguage.English ? EnglishLevels[id - 1] : RussianLevels[id - 1];
        }

        private static CampaignLevelDefinition[] CreateRussianLevels()
        {
            var levels = new List<CampaignLevelDefinition>(CreateClassicLevels());
            foreach (var quote in ModernCampaignQuotes.Quotes)
                levels.Add(Level(levels.Count + 1, quote.Russian, quote.AuthorRussian,
                    quote.SourceRussian + " • перевод для игры", quote.Url));
            return levels.ToArray();
        }

        private static CampaignLevelDefinition[] CreateEnglishLevels()
        {
            // These are our own translations of the Russian public-domain originals,
            // rather than text taken from any published English translation.
            string[] translations =
            {
                "And who are the judges?", "A human being is a mystery.",
                "Russia cannot be understood by reason…", "And Vaska listens, but keeps eating.",
                "Brevity is the sister of talent.", "Learn to govern yourself…",
                "The little chest simply opened.", "Happy people do not watch the clock.",
                "Every age surrenders to love…", "How can the heart express itself?",
                "A thought once spoken is a lie.", "A lonely sail gleams white…",
                "But the cart is still there.", "My friends, our bond is beautiful!",
                "Frost and sunshine; a wonderful day!", "The Molchalins prosper in this world!",
                "The houses are new, but the prejudices are old.", "Where is it better? Where we are not.",
                "Glad to serve, but loath to flatter.", "What are you laughing at? Yourselves!",
                "Everything in a person should be beautiful…", "Blessed is the believer; the world feels warm!",
                "The powerless are always guilty before the powerful…", "I want to live, to think and suffer…",
                "What Russian does not love a fast ride?", "All happy families resemble one another…",
                "Your guilt is that I want to eat.", "There is a brief but wondrous time in early autumn…",
                "You need not be a poet, but must be a citizen.",
                "Greatness cannot exist without simplicity, goodness, and truth."
            };
            var levels = new List<CampaignLevelDefinition>();
            foreach (var original in CreateClassicLevels())
                levels.Add(Level(original.Id, translations[original.Id - 1], EnglishAuthor(original.QuoteAuthor),
                    "Game translation • " + EnglishClassicSource(original.Id), original.QuoteSourceUrl, GameLanguage.English));
            foreach (var quote in ModernCampaignQuotes.Quotes)
                levels.Add(Level(levels.Count + 1, quote.English, quote.AuthorEnglish,
                    quote.SourceEnglish, quote.Url, GameLanguage.English));
            return levels.ToArray();
        }

        private static string EnglishAuthor(string author)
        {
            switch (author)
            {
                case "Александр Грибоедов": return "Alexander Griboyedov";
                case "Фёдор Достоевский": return "Fyodor Dostoevsky";
                case "Фёдор Тютчев": return "Fyodor Tyutchev";
                case "Иван Крылов": return "Ivan Krylov";
                case "Антон Чехов": return "Anton Chekhov";
                case "Александр Пушкин": return "Alexander Pushkin";
                case "Михаил Лермонтов": return "Mikhail Lermontov";
                case "Николай Гоголь": return "Nikolai Gogol";
                case "Лев Толстой": return "Leo Tolstoy";
                case "Николай Некрасов": return "Nikolai Nekrasov";
                default: throw new ArgumentException("Unknown classic author.", nameof(author));
            }
        }

        private static string EnglishClassicSource(int id)
        {
            string[] sources =
            {
                "Woe from Wit, Act II, Chatsky", "Letter to M. Dostoevsky, 16 August 1839",
                "Russia Cannot Be Understood by Reason, opening line", "The Cat and the Cook",
                "Letter to Alexander Chekhov, 11 April 1889", "Eugene Onegin, Chapter IV, XVI",
                "The Little Chest, final line", "Woe from Wit, Act I, Sophia",
                "Eugene Onegin, Chapter VIII, XXIX", "Silentium!, second stanza",
                "Silentium!, second stanza", "The Sail, opening line",
                "The Swan, the Pike and the Crayfish, final line", "19 October, 1825",
                "Winter Morning, opening line", "Woe from Wit, Act IV, Chatsky",
                "Woe from Wit, Act II, Chatsky", "Woe from Wit, Act I, dialogue",
                "Woe from Wit, Act II, Chatsky", "The Government Inspector, Act V, VIII",
                "Uncle Vanya, Act II, Astrov, excerpt", "Woe from Wit, Act I, Chatsky",
                "The Wolf and the Lamb, opening line", "Elegy, 1830, second stanza",
                "Dead Souls, Vol. I, Chapter XI", "Anna Karenina, Part I, Chapter I, excerpt",
                "The Wolf and the Lamb, the Wolf", "There Is in Early Autumn, opening lines",
                "The Poet and the Citizen", "War and Peace, Vol. IV, Part III, Chapter XVIII"
            };
            return sources[id - 1];
        }

        private static CampaignLevelDefinition[] CreateClassicLevels()
        {
            // Stable IDs preserve campaign unlocks and stars in existing saves.
            // Sources are checked against the works themselves; see docs/QUOTE_SOURCES_V10.md.
            return new[]
            {
                Level(1, "А судьи кто?", "Александр Грибоедов", "Горе от ума, действие II, Чацкий", Griboedov),
                Level(2, "Человек есть тайна.", "Фёдор Достоевский", "Письмо М. М. Достоевскому, 16 августа 1839", "https://rvb.ru/dostoevski/01text/vol15/01text/354.htm"),
                Level(3, "Умом — Россию не понять…", "Фёдор Тютчев", "Умом Россию не понять, первая строка", Wiki + "Умом_Россию_не_понять_(Тютчев)/ПСС_2002_(СО)"),
                Level(4, "А Васька слушает, да ест.", "Иван Крылов", "Кот и Повар", Wiki + "Кот_и_Повар_(Крылов)"),
                Level(5, "Краткость — сестра таланта.", "Антон Чехов", "Письмо Ал. П. Чехову, 11 апреля 1889 (№ 632)", Wiki + "Письма._(Октябрь_1888_-_декабрь_1889)_(Чехов)"),
                Level(6, "Учитесь властвовать собою…", "Александр Пушкин", "Евгений Онегин, глава IV, строфа XVI", Onegin),
                Level(7, "А Ларчик просто открывался.", "Иван Крылов", "Ларчик, заключительная строка", Wiki + "Ларчик_(Крылов)"),
                Level(8, "Счастливые часов не наблюдают.", "Александр Грибоедов", "Горе от ума, действие I, София", Griboedov),
                Level(9, "Любви все возрасты покорны…", "Александр Пушкин", "Евгений Онегин, глава VIII, строфа XXIX", Onegin),
                Level(10, "Как сердцу высказать себя?", "Фёдор Тютчев", "Silentium!, вторая строфа", Silentium),
                Level(11, "Мысль изреченная есть ложь.", "Фёдор Тютчев", "Silentium!, вторая строфа", Silentium),
                Level(12, "Белеет парус одинокой…", "Михаил Лермонтов", "Парус, первая строка", Wiki + "Парус_(Лермонтов)"),
                Level(13, "Да только воз и ныне там.", "Иван Крылов", "Лебедь, Щука и Рак, заключительная строка", Wiki + "Лебедь,_Щука_и_Рак_(Крылов)"),
                Level(14, "Друзья мои, прекрасен наш союз!", "Александр Пушкин", "19 октября, 1825", Wiki + "19_октября_(Пушкин)"),
                Level(15, "Мороз и солнце; день чудесный!", "Александр Пушкин", "Зимнее утро, первая строка", Wiki + "Зимнее_утро_(Пушкин)"),
                Level(16, "Молчалины блаженствуют на свете!", "Александр Грибоедов", "Горе от ума, действие IV, Чацкий", Griboedov),
                Level(17, "Дома новы, но предрассудки стары.", "Александр Грибоедов", "Горе от ума, действие II, Чацкий", Griboedov),
                Level(18, "Где ж лучше? Где нас нет.", "Александр Грибоедов", "Горе от ума, действие I, диалог Софии и Чацкого", Griboedov),
                Level(19, "Служить бы рад, прислуживаться тошно.", "Александр Грибоедов", "Горе от ума, действие II, Чацкий", Griboedov),
                Level(20, "Чему смеётесь? Над собою смеётесь!", "Николай Гоголь", "Ревизор, действие V, явление VIII, Городничий", Wiki + "Ревизор_(Гоголь)/Действие_V"),
                Level(21, "В человеке должно быть всё прекрасно…", "Антон Чехов", "Дядя Ваня, действие второе, Астров (начало реплики)", Wiki + "Дядя_Ваня_(Чехов)/Действие_второе"),
                Level(22, "Блажен, кто верует, тепло ему на свете!", "Александр Грибоедов", "Горе от ума, действие I, Чацкий", Griboedov),
                Level(23, "У сильного всегда бессильный виноват…", "Иван Крылов", "Волк и Ягнёнок, первая строка", Wiki + "Волк_и_Ягнёнок_(Крылов)"),
                Level(24, "Я жить хочу, чтоб мыслить и страдать…", "Александр Пушкин", "Элегия, 1830 (строка второй строфы)", Wiki + "Элегия_(Пушкин)"),
                Level(25, "И какой же русский не любит быстрой езды?", "Николай Гоголь", "Мёртвые души, том I, глава XI", Wiki + "Мёртвые_души_(Гоголь)/Том_I/Глава_XI"),
                Level(26, "Все счастливые семьи похожи друг на друга…", "Лев Толстой", "Анна Каренина, часть I, глава I (начало предложения)", Wiki + "Анна_Каренина_(Толстой)/Часть_I/Глава_I"),
                Level(27, "Ты виноват уж тем, что хочется мне кушать.", "Иван Крылов", "Волк и Ягнёнок, реплика Волка", Wiki + "Волк_и_Ягнёнок_(Крылов)"),
                Level(28, "Есть в осени первоначальной короткая, но дивная пора…", "Фёдор Тютчев", "Есть в осени первоначальной, первые две строки", Wiki + "Есть_в_осени_первоначальной_(Тютчев)/ПСС_2002_(СО)"),
                Level(29, "Поэтом можешь ты не быть, но гражданином быть обязан.", "Николай Некрасов", "Поэт и гражданин, реплика Гражданина", Wiki + "Поэт_и_гражданин_(Некрасов)"),
                Level(30, "И нет величия там, где нет простоты, добра и правды.", "Лев Толстой", "Война и мир, том IV, часть III, глава XVIII", "https://ilibrary.ru/text/11/p.312/index.html")
            };
        }

        private const string Wiki = "https://ru.wikisource.org/wiki/";
        private const string Griboedov = Wiki + "Горе_от_ума_(Грибоедов)/Версия_2";
        private const string Onegin = Wiki + "Евгений_Онегин_(Пушкин)/СС_1959_(СО)";
        private const string Silentium = Wiki + "Silentium!_(Тютчев)/ПСС_1987_(СО)";

        private static CampaignLevelDefinition Level(int id, string text, string author, string source, string sourceUrl,
            GameLanguage language = GameLanguage.Russian)
        {
            string[] chapters = language == GameLanguage.English
                ? new[] { "First Quotes", "Thinking Aloud", "The Power of Words", "Words and People", "Great Lines", "Quote Master",
                    "New Voices", "Stage and Screen", "A World of Ideas", "Make a Difference", "Find Your Path", "Beyond the Spotlight" }
                : new[] { "Первые цитаты", "Мысли вслух", "Сила слова", "Слова и люди", "Великие строки", "Мастер цитат",
                    "Новые голоса", "Сцена и экран", "Мир идей", "Меняя мир", "Найти свой путь", "За светом софитов" };
            if(language==GameLanguage.Spanish)chapters=new[]{"Primeras citas","Pensar en voz alta","Poder de la palabra","Palabras y personas","Grandes frases","Maestro de citas","Nuevas voces","Escena y pantalla","Mundo de ideas","Deja tu huella","Busca tu camino","Tras los focos"};
            if(language==GameLanguage.Portuguese)chapters=new[]{"Primeiras frases","Pensar em voz alta","Poder da palavra","Palavras e pessoas","Grandes frases","Mestre das frases","Novas vozes","Palco e tela","Mundo de ideias","Faça a diferença","Seu caminho","Além das luzes"};
            float tickInterval = .38f - .13f * (Math.Min(29, id - 1) / 29f);
            int letterCount = 3 + Math.Min(3, (id + 2) / 8);
            int obstacleCount = id <= 30 ? 3 + (id - 1) / 2 : Math.Min(24, 17 + (id - 30) / 4);
            return new CampaignLevelDefinition(id, text, author, source, sourceUrl, tickInterval,
                letterCount, obstacleCount, chapters[(id - 1) / 5], language);
        }
    }
}
