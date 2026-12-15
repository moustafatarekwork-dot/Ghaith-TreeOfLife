using System.Collections.Generic;
using Ghaith.Dialogue;
using Ghaith.Plants;

namespace Ghaith.EditorTools
{
    /// <summary>Arabic content for Level 2, the Valley of Plants (pests and helpful insects).</summary>
    public static class ValleyContent
    {
        private const string G = "غيث";
        private static DialogueLine L(string t) => new DialogueLine(G, t);

        public static List<DialogueLine> Intro() => new List<DialogueLine>
        {
            L("وصلنا وادي النباتات! هنا الزهور والشجر عايشين مع حشرات كتير."),
            L("فيه حشرات بتأذي النبات، وفيه حشرات صحاب بتساعده. المهم نعرف نفرّق بينهم."),
            L("معانا أداة جديدة: برطمان الدعسوقات، زرار 5. يلا نمشي ونشوف."),
        };

        public static List<DialogueLine> FoundPests() => new List<DialogueLine>
        {
            L("شجرة التفاح دي أوراقها مخرّمة وملفوفة.. وفيه حاجات صغيرة ماشية عليها!"),
            L("قبل ما نعمل أي حاجة، نفحصها بالعدسة ونفهم مين اللي بيأذيها."),
        };

        public static List<DialogueLine> PestsHealed() => new List<DialogueLine>
        {
            L("شايف؟ الدعسوقات أكلت المن من غير أي مبيدات تضر الشجرة أو التربة."),
            L("ودي اسمها مكافحة طبيعية: حشرة نافعة بتحمي النبات من حشرة ضارة."),
        };

        public static List<DialogueLine> FoundBees() => new List<DialogueLine>
        {
            L("بص حقل الزهور ده! مليان نحل بيطير حوالين الزهور."),
            L("ناس كتير بتخاف من النحل وعايزة تطرده.. بس هو بيعمل إيه هنا بالظبط؟ يلا نفحص."),
        };

        public static List<DialogueLine> Pollinated() => new List<DialogueLine>
        {
            L("النحل نقل حبوب اللقاح من زهرة لزهرة، والزهور بقت ثمار! والثمار فيها بذور جديدة."),
            L("يعني لو طردنا النحل، مكانش هيبقى فيه ثمار ولا بذور."),
            L("دلوقتي نزرع زهور قدام عشان الحشرات النافعة تفضل في الوادي. محتاجين مياه من النافورة الأول."),
        };

        public static List<DialogueLine> Grown() => new List<DialogueLine>
        {
            L("حديقة الزهور كبرت! كده الدعسوقات والنحل هيلاقوا بيت وأكل طول السنة."),
            L("الوادي رجع متوازن.. والبوابة الدايرية بتنوّر. يلا!"),
        };

        public static List<DialogueLine> Ending() => new List<DialogueLine>
        {
            L("دي بذرة التوازن! تالت بذرة في رحلتنا لشجرة الحياة."),
        };

        public static void FillPests(PlantCase c)
        {
            c.id = "L3_tree_pests";
            c.plantName = "شجرة التفاح";
            c.leaves = "الأوراق مخرّمة وملفوفة، وعلى ضهرها حشرات خضرا صغيرة كتير لازقة في بعض.";
            c.soil = "التربة رطبة ومعتدلة، مش ناشفة ومش غرقانة.";
            c.roots = "الجذور سليمة.";
            c.question = "إيه اللي بيأذي الشجرة، وإيه أحسن حل؟";
            c.options = new List<DiagnosisOption>
            {
                new DiagnosisOption { text = "عطشانة، نسقيها", correct = false,
                    feedback = "التربة رطبة كويس. المشكلة مش في المياه، المشكلة في الحشرات اللي على الأوراق." },
                new DiagnosisOption { text = "حشرات المن، ونجيب دعسوقات تاكلها", correct = true,
                    feedback = "صح! الحشرات الخضرا دي اسمها المن، وبتمص عصارة الأوراق. الدعسوقة بتاكل المن، فهي حل طبيعي ومن غير سموم." },
                new DiagnosisOption { text = "نرش مبيد قوي على الشجرة كلها", correct = false,
                    feedback = "المبيد القوي هيموّت الحشرات النافعة كمان، زي النحل والدعسوقات، وممكن يضر التربة. فيه حل أذكى." },
            };
            c.learnedFact = "الدعسوقة حشرة نافعة بتاكل المن اللي بيأذي الأوراق.";
        }

        public static void FillBees(PlantCase c)
        {
            c.id = "L3_meadow_bees";
            c.plantName = "حقل الزهور";
            c.leaves = "الزهور مفتوحة وألوانها حلوة، والنحل بيقف على كل زهرة شوية وبعدين يطير للي بعدها.";
            c.soil = "التربة كويسة والزهور صحتها ممتازة.";
            c.roots = "";
            c.question = "النحل بيعمل إيه في الزهور؟";
            c.options = new List<DiagnosisOption>
            {
                new DiagnosisOption { text = "بيأكل الزهور ولازم نطرده", correct = false,
                    feedback = "لأ خالص! النحل مش بيأذي الزهور. هو بياخد رحيق صغير وبيدّي الزهرة حاجة أهم بكتير." },
                new DiagnosisOption { text = "بينقل حبوب اللقاح عشان الزهور تبقى ثمار", correct = true,
                    feedback = "بالظبط! النحل بينقل حبوب اللقاح من زهرة لزهرة، وده اسمه التلقيح. من غيره الزهور مش هتطلع ثمار ولا بذور." },
                new DiagnosisOption { text = "بيدوّر على مياه", correct = false,
                    feedback = "النحل بيدوّر على الرحيق مش المياه، وفي نفس الوقت بيساعد الزهور تتلقّح." },
            };
            c.learnedFact = "النحل بينقل حبوب اللقاح، ومن غيره كتير من الزهور مش بتطلع ثمار.";
        }
    }
}
