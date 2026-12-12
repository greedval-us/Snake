namespace SnakeWords
{
    // Paired, append-only content: index zero is saved level 31 in both languages.
    // Primary sources, excerpt boundaries and translation provenance are documented
    // in docs/QUOTE_SOURCES_V10.md. No song lyrics or film dialogue are used here.
    internal static class ModernCampaignQuotes
    {
        internal sealed class Quote
        {
            internal readonly string Russian, English, AuthorRussian, AuthorEnglish, SourceRussian, SourceEnglish, Url;
            internal Quote(string russian, string english, string authorRussian, string authorEnglish,
                string sourceRussian, string sourceEnglish, string url)
            {
                Russian = russian; English = english; AuthorRussian = authorRussian; AuthorEnglish = authorEnglish;
                SourceRussian = sourceRussian; SourceEnglish = sourceEnglish; Url = url;
            }
        }

        private const string Swift = "https://meet.nyu.edu/advice/application-tips/advice-to-college-applicants-from-taylor-swifts-nyu-commencement/";
        private const string Federer = "https://home.dartmouth.edu/news/2024/06/2024-commencement-address-roger-federer";
        private const string Denzel = "https://almanac.upenn.edu/archive/volumes/v57/n34/comm-washington.html";
        private const string Legend = "https://almanac.upenn.edu/archive/volumes/v60/n35/commencement-legend.html";
        private const string Michelle = "https://obamawhitehouse.archives.gov/the-press-office/2016/04/23/remarks-first-lady-jackson-state-university-commencement";
        private const string Malala = "https://malala.org/news-and-voices/malala-nobel-speech";
        private const string Berklee = "https://www.berklee.edu/news/berklee-now/missy-elliott-justin-timberlake-alex-lacamoire-honored-berklee-college-music";

        internal static readonly Quote[] Quotes =
        {
            new Quote("Никогда не стыдись своих попыток.", "Never be ashamed of trying.", "Тейлор Свифт", "Taylor Swift",
                "Речь выпускникам Нью-Йоркского университета, 2022", "NYU Commencement, 2022", Swift),
            new Quote("Лёгкость без усилий — это миф.", "Effortless is a myth.", "Роджер Федерер", "Roger Federer",
                "Речь выпускникам Дартмута, 2024", "Dartmouth Commencement, 2024", Federer),
            new Quote("Каждый неудачный опыт — ещё один шаг к успеху.", "Every failed experiment is one step closer to success.",
                "Дензел Вашингтон", "Denzel Washington", "Речь выпускникам Пенсильванского университета, 2011",
                "Penn Commencement, 2011", Denzel),
            new Quote("Прими своё незнание и преврати его в преимущество.", "Accept your lack of knowledge, and use it as your asset.",
                "Натали Портман", "Natalie Portman", "День выпускников Гарварда, 2015", "Harvard Class Day, 2015",
                "https://news.harvard.edu/gazette/story/2015/05/portman-i-too-battled-self-doubt/"),
            new Quote("Если не я, то кто? А если не сейчас, то когда?", "If not me, who? And if not now, when?", "Эмма Уотсон", "Emma Watson",
                "Выступление HeForShe, 2014, цитируется ООН Женщины", "HeForShe, 2014, quoted by UN Women",
                "https://eca.unwomen.org/sites/default/files/2022-12/Art%26Creativity_Book_Online_1.pdf"),
            new Quote("Ты прошёл слишком далеко, чтобы сдаваться.", "You have come too far to quit.", "Мисси Эллиотт", "Missy Elliott",
                "Речь выпускникам Беркли, 2019", "Berklee Commencement, 2019", Berklee),
            new Quote("Люби свою работу и людей вокруг.", "Love your work, love the people around you.", "Джон Ледженд", "John Legend",
                "Речь выпускникам Пенсильванского университета, 2014, фрагмент", "Penn Commencement, 2014, excerpt", Legend),
            new Quote("Если можем, то должны.", "Because we can, we must.", "Боно", "Bono",
                "Речь выпускникам Пенсильванского университета, 2004", "Penn Commencement, 2004",
                "https://almanac.upenn.edu/archive/v50/n34/commence-b.html"),
            new Quote("Выбор остаётся за тобой.", "The choice is yours.", "Джоди Фостер", "Jodie Foster",
                "Речь выпускникам Пенсильванского университета, 2006", "Penn Commencement, 2006",
                "https://almanac.upenn.edu/archive/volumes/v52/n34/commence06-jf.html"),
            new Quote("Трудись, будь добрым, и удивительные вещи случатся.", "Work hard, be kind, and amazing things will happen.",
                "Конан О’Брайен", "Conan O’Brien", "Речь выпускникам Дартмута, 2011", "Dartmouth Commencement, 2011",
                "https://www.flickr.com/photos/dartmouthflickr/5825746839"),
            new Quote("А жизнь — это импровизация.", "And life is an improvisation.", "Стивен Кольбер", "Stephen Colbert",
                "Речь выпускникам Северо-Западного университета, 2011", "Northwestern Commencement, 2011",
                "https://media.soc.northwestern.edu/publications/SoC_2011Annual_Report2012Calendar.pdf"),
            new Quote("Справедливости можно добиваться каждый день…", "Justice can be an everyday pursuit…", "Том Хэнкс", "Tom Hanks",
                "Речь выпускникам Гарварда, 2023, фрагмент", "Harvard Commencement, 2023, excerpt",
                "https://www.harvard.edu/media-relations/2023/05/25/tom-hanks-commencement-speech/"),
            new Quote("Такого понятия, как провал, не существует.", "There is no such thing as failure.", "Опра Уинфри", "Oprah Winfrey",
                "Речь выпускникам Гарварда, 2013", "Harvard Commencement, 2013",
                "https://news.harvard.edu/gazette/story/2013/05/winfreys-commencement-address/"),
            new Quote("Мастерство — самый убедительный ответ, который ты можешь дать…", "Excellence is the most powerful answer you can give…",
                "Мишель Обама", "Michelle Obama", "Речь выпускникам университета Джексона, 2016, фрагмент",
                "Jackson State Commencement, 2016, excerpt", Michelle),
            new Quote("Мы должны действовать, а не ждать.", "We must work… not wait.", "Малала Юсуфзай", "Malala Yousafzai",
                "Нобелевская лекция, 2014, фрагмент", "Nobel Lecture, 2014, excerpt", Malala),
            new Quote("Стоит нам начать действовать, и надежда повсюду.", "Once we start to act, hope is everywhere.", "Грета Тунберг", "Greta Thunberg",
                "TEDxСтокгольм, 2018", "TEDxStockholm, 2018",
                "https://blog.ted.com/these-young-women-might-just-save-the-planet/amp/"),
            new Quote("Твоё время ограничено…", "Your time is limited…", "Стив Джобс", "Steve Jobs",
                "Речь выпускникам Стэнфорда, 2005, фрагмент", "Stanford Commencement, 2005, excerpt",
                "https://news.stanford.edu/stories/2005/06/youve-got-find-love-jobs-says"),
            new Quote("Не позволяй сложности остановить тебя.", "Don’t let complexity stop you.", "Билл Гейтс", "Bill Gates",
                "Речь выпускникам Гарварда, 2007", "Harvard Commencement, 2007",
                "https://news.harvard.edu/gazette/story/2007/06/remarks-of-bill-gates-harvard-commencement-2007/"),
            new Quote("Нужно просто начать действовать.", "You just have to get started.", "Марк Цукерберг", "Mark Zuckerberg",
                "Речь выпускникам Гарварда, 2017", "Harvard Commencement, 2017",
                "https://news.harvard.edu/gazette/story/2017/05/mark-zuckerbergs-speech-as-written-for-harvards-class-of-2017/"),
            new Quote("Находи смелость в самом испытании.", "Find the courage in the challenge.", "Тим Кук", "Tim Cook",
                "Речь выпускникам Стэнфорда, 2019", "Stanford Commencement, 2019",
                "https://news.stanford.edu/stories/2019/06/remarks-tim-cook-2019-stanford-commencement"),
            new Quote("Именно упорный труд создаёт перемены.", "It’s hard work that creates change.", "Шонда Раймс", "Shonda Rhimes",
                "Речь выпускникам Дартмута, 2014", "Dartmouth Commencement, 2014",
                "https://home.dartmouth.edu/news/2014/06/shonda-rhimes-91-delivers-lesson-packed-commencement-address"),
            new Quote("Нам не нужно волшебство, чтобы изменить мир…", "We do not need magic to change the world…", "Джоан Роулинг", "J. K. Rowling",
                "Речь выпускникам Гарварда, 2008, фрагмент", "Harvard Commencement, 2008, excerpt",
                "https://news.harvard.edu/gazette/story/2008/06/text-of-j-k-rowling-speech/"),
            new Quote("Теперь тебе нужно самому поддерживать себя…", "You need to be your own cheerleader now…", "Минди Калинг", "Mindy Kaling",
                "Речь выпускникам Дартмута, 2018, фрагмент", "Dartmouth Commencement, 2018, excerpt",
                "https://home.dartmouth.edu/news/2018/06/2018-commencement-address-mindy-kaling-01"),
            new Quote("Всё это часть пути.", "It’s all part of the journey.", "Джастин Тимберлейк", "Justin Timberlake",
                "Речь выпускникам Беркли, 2019", "Berklee Commencement, 2019", Berklee),
            new Quote("Учись жить рядом с неловкостью.", "Learn to live alongside cringe.", "Тейлор Свифт", "Taylor Swift",
                "Речь выпускникам Нью-Йоркского университета, 2022", "NYU Commencement, 2022", Swift),
            new Quote("Жизнь больше теннисного корта.", "Life is bigger than the court.", "Роджер Федерер", "Roger Federer",
                "Речь выпускникам Дартмута, 2024", "Dartmouth Commencement, 2024", Federer),
            new Quote("Никогда не унывай. Никогда не сдерживай себя.", "Never be discouraged. Never hold back.", "Дензел Вашингтон", "Denzel Washington",
                "Речь выпускникам Пенсильванского университета, 2011", "Penn Commencement, 2011", Denzel),
            new Quote("Страх заставляет нас отступать.", "Fear makes us hold back.", "Джон Ледженд", "John Legend",
                "Речь выпускникам Пенсильванского университета, 2014", "Penn Commencement, 2014", Legend),
            new Quote("Никаких уловок. Никаких обходных путей. Никакого нытья.", "No cutting corners. No taking shortcuts. No whining.",
                "Мишель Обама", "Michelle Obama", "Речь выпускникам университета Джексона, 2016", "Jackson State Commencement, 2016", Michelle),
            new Quote("Теперь пора сделать большой шаг.", "Now it is time to take a leap.", "Малала Юсуфзай", "Malala Yousafzai",
                "Нобелевская лекция, 2014", "Nobel Lecture, 2014", Malala)
        };
    }
}
