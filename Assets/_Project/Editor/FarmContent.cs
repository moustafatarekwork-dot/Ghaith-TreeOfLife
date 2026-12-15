using System.Collections.Generic;
using Ghaith.Dialogue;
using Ghaith.Plants;

namespace Ghaith.EditorTools
{
    /// <summary>Arabic content for Level 4, the Little Farmer (compost, sowing, protecting crops).</summary>
    public static class FarmContent
    {
        private const string G = "غيث";
        private static DialogueLine L(string t) => new DialogueLine(G, t);

        public static List<DialogueLine> Intro() => new List<DialogueLine>
        {
            L("وصلنا مزرعة الوادي! هنا الناس بتزرع أكلها: طماطم وجزر وخس وذرة."),
            L("بس الحوض الكبير اللي قدام مبقاش بيطلّع حاجة. وفيه خنافس ماشية في الطريق، خلي بالك منها."),
            L("أداة رقم 5 هنا هي شكارة السماد. يلا بينا."),
        };

        public static List<DialogueLine> FirstHurt() => new List<DialogueLine>
        {
            L("آي! الخنافس دي بتعض. اقفز فوقها أو نط من فوقها."),
        };

        public static List<DialogueLine> FoundBed() => new List<DialogueLine>
        {
            L("ده حوض الطماطم. التربة لونها باهت وناشفة، ومفيش ولا زرعة طالعة."),
            L("قبل ما نزرع، نفحص التربة ونفهم مالها."),
        };

        public static List<DialogueLine> Composted() => new List<DialogueLine>
        {
            L("السماد العضوي ده معمول من بقايا الأكل والورق اللي اتحللت. رجّع للتربة الغذا اللي اتاخد منها."),
            L("دلوقتي التربة غنية وجاهزة. نزرع البذرة ونسقيها."),
        };

        public static List<DialogueLine> PestsArrive() => new List<DialogueLine>
        {
            L("يا خبر! سرب جراد جاي على الزرعة! لو وقف عليها هياكلها والنمو هيقف."),
            L("مش هنرش سموم.. هنبعدهم بإيدينا! اقفز فوق كل جرادة."),
        };

        public static List<DialogueLine> Harvest() => new List<DialogueLine>
        {
            L("الطماطم طلعت! حمرا وحلوة. ده نتيجة تربة غنية، ومياه بحساب، وحماية من الآفات."),
            L("وفي قلب أكبر طماطماية لقيت بذرة بتنوّر.. بذرة الحصاد! والبوابة اتفتحت."),
        };

        public static List<DialogueLine> Ending() => new List<DialogueLine>
        {
            L("كده معانا بذرة النمو، والتوازن، والجذور، والحصاد. يلا على شجرة الحياة!"),
        };

        public static void FillBed(PlantCase c)
        {
            c.id = "L5_tired_soil";
            c.plantName = "حوض الطماطم";
            c.leaves = "الزرعات القديمة كانت أوراقها صفرا فاتحة وصغيرة، ونموها ضعيف.";
            c.soil = "التربة لونها باهت وترابية، مفيهاش أي بقايا أوراق ولا ديدان. الحوض ده اتزرع طماطم سنين ورا بعض.";
            c.roots = "الجذور سليمة بس صغيرة وضعيفة.";
            c.question = "التربة دي محتاجة إيه قبل الزراعة؟";
            c.options = new List<DiagnosisOption>
            {
                new DiagnosisOption { text = "مياه كتير", correct = false,
                    feedback = "المياه مهمة، بس مش هترجّع الغذا اللي اتاخد من التربة. المشكلة إنها تعبانة وفقيرة." },
                new DiagnosisOption { text = "سماد عضوي يرجّع غذاها", correct = true,
                    feedback = "صح! الزراعة سنين ورا بعض بتسحب الغذا من التربة. السماد العضوي (الكومبوست) بيرجّعه بطريقة طبيعية." },
                new DiagnosisOption { text = "مبيد حشري", correct = false,
                    feedback = "مفيش حشرات هنا أصلًا. التربة نفسها فقيرة ومحتاجة غذا." },
            };
            c.learnedFact = "الكومبوست سماد طبيعي من بقايا النباتات والأكل، بيرجّع الغذا للتربة.";
        }
    }
}
