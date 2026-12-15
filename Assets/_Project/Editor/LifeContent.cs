using System.Collections.Generic;
using Ghaith.Dialogue;
using Ghaith.Plants;

namespace Ghaith.EditorTools
{
    /// <summary>Arabic content for Level 5, the Tree of Life (finale and boss).</summary>
    public static class LifeContent
    {
        private const string G = "غيث";
        private static DialogueLine L(string t) => new DialogueLine(G, t);

        public static List<DialogueLine> Intro() => new List<DialogueLine>
        {
            L("وصلنا أرض شجرة الحياة.. بس شوف! كل حاجة رمادي وبنفسجي، والعفن منتشر في كل حتة."),
            L("محتاجين نستخدم كل اللي اتعلمناه: نشخّص الأول، وبعدين نعالج صح."),
            L("وكل نبتة هنعالجها هترجّع شوية لون للمكان. يلا!"),
        };

        public static List<DialogueLine> FirstHurt() => new List<DialogueLine>
        {
            L("آي! العفن هنا أقوى. خلي بالك من أوراقك الخضرا."),
        };

        public static List<DialogueLine> FoundSapling1() => new List<DialogueLine> { L("شتلة صغيرة دبلانة.. تفتكر مالها؟ يلا نفحص."), };
        public static List<DialogueLine> Sapling1Healed() => new List<DialogueLine> { L("الشتلة صحيت! وبص، اللون بدأ يرجع للأرض حوالينا."), };
        public static List<DialogueLine> FoundSapling2() => new List<DialogueLine> { L("الشتلة دي عليها حشرات كتير.. فاكر الدعسوقات صحابنا؟"), };
        public static List<DialogueLine> Sapling2Healed() => new List<DialogueLine> { L("ممتاز! نص الأرض رجعت. فاضل شجرة الحياة نفسها."), };

        public static List<DialogueLine> BossAppears() => new List<DialogueLine>
        {
            L("وحش العفن! هو اللي سمّم جذور شجرة الحياة."),
            L("جلده ناشف ومش هيتأثر وهو صاحي. استنى لما يهجم ويدوخ، وبعدين اقفز فوق راسه. 3 مرات!"),
        };

        public static List<DialogueLine> BossDefeated() => new List<DialogueLine>
        {
            L("هزمناه! العفن بيتلاشى.. يلا نفحص شجرة الحياة."),
        };

        public static List<DialogueLine> TreeAwake() => new List<DialogueLine>
        {
            L("شجرة الحياة صحيت! بص النور اللي طالع منها!"),
            L("كل بذرة جمعناها كانت درس: النمو، والتوازن، والجذور، والحصاد.. ومع بعض عملوا بذرة الحياة."),
        };

        public static List<DialogueLine> Ending() => new List<DialogueLine>
        {
            L("شكرًا إنك كنت معايا في الرحلة. افتكر دايمًا: النبات مش بيتكلم، بس بيقولنا محتاج إيه لو عرفنا نبص كويس."),
        };

        public static void FillThirsty(PlantCase c)
        {
            c.id = "L6_sapling_thirsty";
            c.plantName = "الشتلة الأولى";
            c.leaves = "الأوراق وقعت كلها تقريبًا، والفروع ناشفة.";
            c.soil = "التربة ناشفة ومشققة خالص.";
            c.roots = "الجذور ناشفة بس عايشة.";
            c.question = "الشتلة محتاجة إيه؟";
            c.options = new List<DiagnosisOption>
            {
                new DiagnosisOption { text = "مياه", correct = true, feedback = "صح! تربة مشققة وفروع ناشفة = عطش. هنملا الرشاشة من البير." },
                new DiagnosisOption { text = "نقص الجذور", correct = false, feedback = "الجذور عايشة. المشكلة إن مفيش مياه خالص في التربة." },
                new DiagnosisOption { text = "دعسوقات", correct = false, feedback = "مفيش حشرات هنا. التربة الناشفة هي العلامة." },
            };
            c.learnedFact = "التربة المشققة علامة عطش.";
        }

        public static void FillPests(PlantCase c)
        {
            c.id = "L6_sapling_pests";
            c.plantName = "الشتلة التانية";
            c.leaves = "الأوراق مخرّمة ومليانة حشرات صغيرة ماصة العصارة.";
            c.soil = "التربة رطبة ومعتدلة.";
            c.roots = "الجذور سليمة.";
            c.question = "إيه أحسن علاج؟";
            c.options = new List<DiagnosisOption>
            {
                new DiagnosisOption { text = "مبيد قوي", correct = false, feedback = "المبيد هيموّت الحشرات النافعة كمان. فيه حل طبيعي." },
                new DiagnosisOption { text = "دعسوقات تاكل الحشرات", correct = true, feedback = "بالظبط! المكافحة الطبيعية. جمّع 3 دعسوقات." },
                new DiagnosisOption { text = "مياه أكتر", correct = false, feedback = "التربة رطبة كفاية. المشكلة في الحشرات." },
            };
            c.learnedFact = "الدعسوقة بتحمي النبات من المن.";
        }

        public static void FillTree(PlantCase c)
        {
            c.id = "L6_tree_of_life";
            c.plantName = "شجرة الحياة";
            c.leaves = "مفيش ورقة واحدة. الفروع رمادي ومتغطية عفن.";
            c.soil = "التربة بدأت تتعافى بعد ما الوحش اختفى، بس فاضية من أي حياة.";
            c.roots = "الجذور عايشة! فيها نور خفيف جدًا في القلب.";
            c.question = "إيه اللي هيرجّع شجرة الحياة؟";
            c.options = new List<DiagnosisOption>
            {
                new DiagnosisOption { text = "نغرقها مياه كتير مرة واحدة", correct = false,
                    feedback = "فاكر عفن الجذور؟ المياه الكتير بتأذي. محتاجين توازن." },
                new DiagnosisOption { text = "نقطعها ونزرع غيرها", correct = false,
                    feedback = "الجذور لسه عايشة! الشجرة تقدر ترجع لو اديناها اللي محتاجاه." },
                new DiagnosisOption { text = "التوازن: تربة صحية، ومياه بحساب، وحشرات نافعة، ونور البذور", correct = true,
                    feedback = "بالظبط! ده كل اللي اتعلمناه في الرحلة. يلا نزرع البذور في قلبها." },
            };
            c.learnedFact = "صحة النبات = توازن.";
        }
    }
}
