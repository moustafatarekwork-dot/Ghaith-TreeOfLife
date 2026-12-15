using System.Collections.Generic;
using Ghaith.Dialogue;
using Ghaith.Plants;

namespace Ghaith.EditorTools
{
    /// <summary>Arabic content for Level 3, the Root Cave (roots, rot, compacted soil, earthworms).</summary>
    public static class CaveContent
    {
        private const string G = "غيث";
        private static DialogueLine L(string t) => new DialogueLine(G, t);

        public static List<DialogueLine> Intro() => new List<DialogueLine>
        {
            L("إحنا دلوقتي تحت الأرض، في كهف الجذور. هنا بتعيش جذور شجرة الحياة."),
            L("المكان ضلمة، فهنوّر بالشاشة بتاعتي. خلي بالك من الصخور اللي بتقع، والحفر، والحواف المشققة اللي بتقع لو وقفت عليها."),
            L("الأوراق الخضرا اللي فوق دي هي حياتي. لو خلصوا هنرجع لآخر كريستالة حفظ. يلا بينا!"),
        };

        public static List<DialogueLine> FirstHurt() => new List<DialogueLine>
        {
            L("آي! خسرت ورقة. مخلوقات العفن بتأذي لو لمستها من الجنب. اقفز فوقها عشان تفرقعها!"),
        };

        public static List<DialogueLine> FoundRoots() => new List<DialogueLine>
        {
            L("بص الجذور دي! سودا وطرية ومتغطية فطريات، وحواليها مياه متجمعة."),
            L("ومخلوقات العفن متجمعة حواليها.. لازم نبعدهم الأول، وبعدين نفحص."),
        };

        public static List<DialogueLine> RootsHealed() => new List<DialogueLine>
        {
            L("شلنا الجزء العفن والمياه اتصرفت، والجذور بدأت تطلّع أطراف بيضا جديدة!"),
            L("الجذور بتتنفس هوا من بين حبيبات التربة. لما التربة تغرق، الهوا بيختفي والعفن بيبدأ."),
        };

        public static List<DialogueLine> FoundSoil() => new List<DialogueLine>
        {
            L("هنا جذر صغير مش قادر يكمّل نزول.. التربة ناشفة ومضغوطة زي الحجر."),
            L("يلا نفحصها ونفهم الجذر محتاج إيه."),
        };

        public static List<DialogueLine> SoilHealed() => new List<DialogueLine>
        {
            L("الديدان بدأت تعمل أنفاق! الأنفاق دي بتدخّل هوا ومياه، وفضلاتها سماد طبيعي."),
            L("والجذر نزل لتحت ومستريح. وبص.. بوابة الكريستال نوّرت!"),
        };

        public static List<DialogueLine> Ending() => new List<DialogueLine>
        {
            L("بذرة الجذور! رابع بذرة. فاضل قليل على شجرة الحياة."),
        };

        public static void FillRootRot(PlantCase c)
        {
            c.id = "L4_root_rot";
            c.plantName = "جذور الشجرة";
            c.leaves = "مش باينة هنا، إحنا تحت الأرض. بس فوق، الشجرة أوراقها صفرا ودبلانة.";
            c.soil = "التربة طينة ومليانة مياه، وريحتها وحشة، ومفيش فيها أي هوا.";
            c.roots = "الجذور سودا وطرية وبتتفرك في الإيد، وعليها فطريات رمادي.";
            c.question = "إيه اللي حصل للجذور؟";
            c.options = new List<DiagnosisOption>
            {
                new DiagnosisOption { text = "الجذور عطشانة ومحتاجة مياه", correct = false,
                    feedback = "بالعكس! التربة مليانة مياه. الجذور العطشانة بتبقى ناشفة، مش طرية وسودا." },
                new DiagnosisOption { text = "عفن الجذور من المياه الكتير", correct = true,
                    feedback = "صح! المياه الكتير طردت الهوا من التربة، والجذور اتخنقت وعفنت. هنشيل الجزء العفن ونعمل مجرى للمياه بالجاروف." },
                new DiagnosisOption { text = "الحشرات أكلت الجذور", correct = false,
                    feedback = "مفيش آثار عض ولا حشرات. اللون الأسود والطراوة والفطريات علامات عفن من الرطوبة الزيادة." },
            };
            c.learnedFact = "الجذور السودا الطرية مع تربة غرقانة علامة عفن الجذور.";
        }

        public static void FillCompacted(PlantCase c)
        {
            c.id = "L4_compacted_soil";
            c.plantName = "التربة المضغوطة";
            c.leaves = "النبتة فوق صغيرة وضعيفة، ونموها واقف.";
            c.soil = "التربة رمادي وناشفة ومشققة، وصلبة زي الحجر، والمياه بتتزحلق عليها من غير ما تدخل.";
            c.roots = "الجذر الصغير متني ومش قادر يكمّل نزول لتحت.";
            c.question = "ليه الجذر مش قادر ينزل؟";
            c.options = new List<DiagnosisOption>
            {
                new DiagnosisOption { text = "التربة مضغوطة ومفيهاش هوا", correct = true,
                    feedback = "بالظبط! التربة اتضغطت لحد ما بقت صلبة ومفيش فيها مسام للهوا والمياه. هنفكّكها بالجاروف وبعدين نطلق الديدان تحافظ عليها مفككة." },
                new DiagnosisOption { text = "الجذر محتاج شمس", correct = false,
                    feedback = "الجذور عايشة تحت الأرض ومش محتاجة شمس. مشكلتها هنا في التربة الصلبة." },
                new DiagnosisOption { text = "نرش مياه كتير عليها", correct = false,
                    feedback = "المياه هتتزحلق فوق التربة الصلبة ومش هتدخل. لازم نفكّكها الأول." },
            };
            c.learnedFact = "دودة الأرض صاحبة الفلاح: بتعمل أنفاق للهوا والمياه وبتحوّل البقايا لسماد.";
        }
    }
}
