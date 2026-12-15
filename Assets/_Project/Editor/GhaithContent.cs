using System.Collections.Generic;
using Ghaith.Dialogue;
using Ghaith.Plants;

namespace Ghaith.EditorTools
{
    /// <summary>
    /// Level 1 educational content. The scene builder writes this into ScriptableObject assets
    /// (Assets/_Project/ScriptableObjects), which you can then edit freely in the Inspector.
    /// </summary>
    public static class GhaithContent
    {
        public const string Ghaith = "غيث";

        public static List<DialogueLine> Intro() => new List<DialogueLine>
        {
            new DialogueLine(Ghaith, "وصلنا! دي المدينة اللي كانت زمان مليانة شجر وخضرة.. بس بص بقت عاملة إزاي."),
            new DialogueLine(Ghaith, "شجرة الحياة مستنيانا في مكان ما. بس عشان ننقذها، لازم نفهم الأول النبات بيحتاج إيه عشان يعيش."),
            new DialogueLine(Ghaith, "النبات محتاج: مياه، وضوء شمس، وهوا، وتربة مناسبة، وغذاء. ولو حاجة منهم ناقصة أو زيادة.. بيدبل."),
            new DialogueLine(Ghaith, "شايف الجنينة اللي على الشمال جنب الساحة؟ فيها تلات شتلات دبلانين. يلا نفحصهم واحدة واحدة."),
            new DialogueLine(Ghaith, "وافتكر القاعدة الذهبية: التشخيص الأول، وبعدين العلاج!"),
        };

        public static List<DialogueLine> Mid() => new List<DialogueLine>
        {
            new DialogueLine(Ghaith, "برافو! شفت؟ مش كل نبتة دبلانة محتاجة مياه. يلا على اللي بعدها."),
        };

        public static List<DialogueLine> AllPlants() => new List<DialogueLine>
        {
            new DialogueLine(Ghaith, "التلات شتلات اتشخصوا صح! استنى.. النافورة اللي في نص الساحة بتنوّر!"),
            new DialogueLine(Ghaith, "يلا نروحلها ونشوف فيها إيه."),
        };

        public static List<DialogueLine> Outro() => new List<DialogueLine>
        {
            new DialogueLine(Ghaith, "واحدة كانت عطشانة، وواحدة غرقانة في المياه، وواحدة جذورها متضررة. نفس العلامة، وتلات أسباب مختلفة!"),
            new DialogueLine(Ghaith, "ولأننا فهمنا قبل ما نعالج.. النافورة هترجع تشتغل، والمياه هترجع للمدينة."),
            new DialogueLine(Ghaith, "وبص! دي أول بذرة من بذور شجرة الحياة: بذرة المعرفة. يلا ناخدها!"),
        };

        public static void FillDryPlant(PlantCase c)
        {
            c.id = "L1_plant_dry";
            c.plantName = "شتلة الليمون";
            c.leaves = "الأوراق دبلانة ومرخية، وأطرافها ناشفة وبتتكسر بسهولة.";
            c.soil = "التربة ناشفة جدًا وفاتحة اللون ومشققة. لما تحط صباعك جواها مش بتحس بأي رطوبة.";
            c.roots = "";
            c.question = "تفتكر إيه أنسب خطوة دلوقتي؟";
            c.options = new List<DiagnosisOption>
            {
                new DiagnosisOption { text = "نزوّد السماد عشان تقوى", correct = false,
                    feedback = "مش دلوقتي. السماد على تربة ناشفة ممكن يضر الجذور. العلامات بتقول إن المشكلة نقص مياه." },
                new DiagnosisOption { text = "نسقيها مياه بشكل معتدل", correct = true,
                    feedback = "صح! التربة ناشفة تمامًا، فالنبتة عطشانة. نسقي بهدوء لحد ما التربة ترطب، من غير ما نغرقها." },
                new DiagnosisOption { text = "نقلعها ونزرع غيرها", correct = false,
                    feedback = "استنى! النبتة لسه ممكن تتنقذ. خلينا نعالج السبب الأول." },
            };
            c.learnedFact = "التربة الناشفة المشققة علامة إن النبات محتاج مياه.";
        }

        public static void FillWaterloggedPlant(PlantCase c)
        {
            c.id = "L1_plant_waterlogged";
            c.plantName = "شتلة الجوافة";
            c.leaves = "الأوراق صفرا ودبلانة رغم إن الأرض مبلولة، وفيه أوراق تحت بتقع.";
            c.soil = "التربة مبلولة جدًا وطينية، وفيه مياه واقفة حوالين الساق مش بتتصرف.";
            c.roots = "";
            c.question = "الأوراق دبلانة.. هل هي محتاجة مياه؟";
            c.options = new List<DiagnosisOption>
            {
                new DiagnosisOption { text = "أيوه، نسقيها أكتر", correct = false,
                    feedback = "لأ! التربة غرقانة مياه أصلًا. المياه الزيادة بتخنق الجذور لأنها محتاجة هوا كمان." },
                new DiagnosisOption { text = "نحطها في الضل", correct = false,
                    feedback = "الضل مش هيحل المشكلة. السبب هنا إن المياه كتير والتربة مش بتصرّفها." },
                new DiagnosisOption { text = "نوقف الري ونحسّن تصريف المياه", correct = true,
                    feedback = "ممتاز! الري الزيادة هو اللي ضرّها. نوقف الري لحد ما التربة تنشف شوية، ونعمل مجرى يصرّف المياه الواقفة." },
            };
            c.learnedFact = "المياه الزيادة ممكن تدبّل النبات زي العطش بالظبط، لأن الجذور محتاجة هوا.";
        }

        public static void FillRootDamagePlant(PlantCase c)
        {
            c.id = "L1_plant_roots";
            c.plantName = "شتلة الزيتون";
            c.leaves = "الأوراق دبلانة بشكل غريب: جزء سليم وجزء دبلان، ومش بتتحسن مع الري.";
            c.soil = "رطوبة التربة معتدلة، لا ناشفة ولا غرقانة.";
            c.roots = "لما كشفنا جزء من الجذور لقينا جذور مقطوعة ولونها غامق، وفيه آثار حفر حواليها.";
            c.question = "التربة رطوبتها كويسة.. إيه اللي ممكن يكون سبب المشكلة؟";
            c.options = new List<DiagnosisOption>
            {
                new DiagnosisOption { text = "محتاجة مياه أكتر", correct = false,
                    feedback = "التربة رطبة كفاية. لو زودنا المياه ممكن نضر الجذور أكتر." },
                new DiagnosisOption { text = "مشكلة في الجذور، محتاجين نفحصها أكتر", correct = true,
                    feedback = "شاطر! لما المياه والتربة كويسين والنبتة لسه دبلانة، لازم نبص على الجذور. الجذور هي اللي بتمتص المياه والغذاء، ولو اتضررت النبتة بتدبل. هنعرف أكتر في كهف الجذور." },
                new DiagnosisOption { text = "محتاجة ضوء أكتر بالتأكيد", correct = false,
                    feedback = "الضوء مهم، بس النبتة دي في مكان مشمس زي جيرانها. العلامات بتقول إن المشكلة تحت الأرض." },
            };
            c.learnedFact = "لو الجذور اتضررت، النبات بيدبل حتى لو المياه كفاية.";
        }
    }
}
