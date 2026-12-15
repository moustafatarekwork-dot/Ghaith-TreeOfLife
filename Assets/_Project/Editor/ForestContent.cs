using System.Collections.Generic;
using Ghaith.Dialogue;
using Ghaith.Plants;

namespace Ghaith.EditorTools
{
    /// <summary>Arabic content for the Ancient Forest level (written into ScriptableObjects by ForestBuilder).</summary>
    public static class ForestContent
    {
        private const string G = "غيث";
        private static DialogueLine L(string t) => new DialogueLine(G, t);

        public static List<DialogueLine> Intro() => new List<DialogueLine>
        {
            L("أهلًا بيك في الغابة القديمة! زمان كانت أجمل غابة في العالم.. بس شجرها بدأ يدبل."),
            L("الأدوات بتاعتنا تحت: الرشاشة، والجاروف، والعدسة، وكيس البذور. بالكيبورد هي الأرقام من 1 لـ 4."),
            L("امشي بالأسهم أو A و D، واقفز بالمسافة. يلا نمشي يمين ونشوف إيه اللي حصل للغابة."),
        };

        public static List<DialogueLine> FoundTree() => new List<DialogueLine>
        {
            L("بص الشجرة دي! أوراقها صفرا ودبلانة. بس استنى.. ما نعالجش قبل ما نفهم."),
            L("القاعدة الذهبية: التشخيص الأول، وبعدين العلاج. استخدم العدسة وافحصها."),
        };

        public static List<DialogueLine> ThirstyHealed() => new List<DialogueLine>
        {
            L("شوف! الشجرة بدأت تفرد أوراقها. كانت عطشانة بس، والمياه رجّعتها للحياة."),
            L("بس مش كل شجرة دبلانة محتاجة مياه.. خلينا نكمّل ونشوف."),
        };

        public static List<DialogueLine> FoundWetTree() => new List<DialogueLine>
        {
            L("دي كمان دبلانة.. بس شايف المية المتجمعة حواليها؟ الموضوع هنا مختلف."),
            L("افحصها بالعدسة الأول قبل ما تختار العلاج."),
        };

        public static List<DialogueLine> WetHealed() => new List<DialogueLine>
        {
            L("برافو! المجرى صرّف المياه الزيادة والجذور قدرت تتنفس تاني."),
            L("نفس العلامة، أوراق دبلانة، لكن السبب كان عكس الشجرة الأولانية خالص!"),
            L("دلوقتي عايزين نزرع شجرة جديدة. جمّع بذرة وروح للأرض المجهزة اللي قدام."),
        };

        public static List<DialogueLine> Grown() => new List<DialogueLine>
        {
            L("زرعنا بالترتيب الصح: حفرنا، حطينا البذرة، وسقينا. وبص الشجرة كبرت إزاي!"),
            L("الغابة بدأت ترجع تتنفس.. والبوابة القديمة نوّرت! يلا ندخلها."),
        };

        public static List<DialogueLine> Ending() => new List<DialogueLine>
        {
            L("دي بذرة النمو! تاني بذرة من بذور شجرة الحياة."),
        };

        public static void FillThirsty(PlantCase c)
        {
            c.id = "L2_tree_thirsty";
            c.plantName = "شجرة البرتقال";
            c.leaves = "الأوراق صفرا ومرخية لتحت، وأطرافها ناشفة وبتتكسر لو لمستها.";
            c.soil = "التربة حوالين الجذع ناشفة ومشققة وفاتحة اللون، ومفيش أي رطوبة.";
            c.roots = "الجذور سليمة بس ناشفة.";
            c.question = "إيه سبب ذبول الشجرة؟";
            c.options = new List<DiagnosisOption>
            {
                new DiagnosisOption { text = "عندها حشرات بتاكل الأوراق", correct = false,
                    feedback = "مفيش أي أثر لحشرات على الأوراق. ركّز في التربة: ناشفة ومشققة." },
                new DiagnosisOption { text = "عطشانة ومحتاجة مياه", correct = true,
                    feedback = "صح! التربة الناشفة المشققة والأوراق المرخية معناهم إن الشجرة ناقصها مياه. هنملا الرشاشة من البير ونسقيها." },
                new DiagnosisOption { text = "المياه حواليها كتير", correct = false,
                    feedback = "لأ، التربة ناشفة خالص. المياه الكتير بتخلي التربة طينة وفيها برك." },
            };
            c.learnedFact = "التربة الناشفة المشققة مع أوراق مرخية علامة عطش.";
        }

        public static void FillOverwatered(PlantCase c)
        {
            c.id = "L2_tree_overwatered";
            c.plantName = "شجرة الجوافة";
            c.leaves = "الأوراق صفرا وطرية، وفيه أوراق بتقع حتى وهي لسه خضرا شوية.";
            c.soil = "التربة طينة ومليانة مياه، وفيه بركة متجمعة حوالين الجذع.";
            c.roots = "الجذور لونها غامق وطرية، كأنها مش قادرة تتنفس.";
            c.question = "إيه سبب ذبول الشجرة دي؟";
            c.options = new List<DiagnosisOption>
            {
                new DiagnosisOption { text = "عطشانة، نسقيها كمان", correct = false,
                    feedback = "استنى! لو سقيناها هنغرقها أكتر. التربة أصلًا مليانة مياه." },
                new DiagnosisOption { text = "المياه زيادة والجذور مش بتتنفس", correct = true,
                    feedback = "بالظبط! المياه الزيادة بتخنق الجذور. هنحفر مجرى بالجاروف عشان المياه تتصرف." },
                new DiagnosisOption { text = "محتاجة شمس أكتر", correct = false,
                    feedback = "الشمس واصلة لها كويس. المشكلة الواضحة هنا هي البركة اللي حوالين الجذع." },
            };
            c.learnedFact = "التربة الطينية والجذور الغامقة الطرية علامة إن المياه زيادة.";
        }
    }
}
