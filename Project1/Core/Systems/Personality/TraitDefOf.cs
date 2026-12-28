namespace Project1.Core.Systems.Personality;

public class TraitDefOf
{
    static public readonly TraitDef CommonSense = new("CommonSense")
    {
        NameNegative = "Emotion",
        NamePositive = "Logic"
    };

    static public readonly TraitDef Patience = new("Patience")
    {
        NameNegative = "Impatient",
        NamePositive = "Patient"
    };
    //static public readonly TraitDef Attention = new TraitDef("Attention")
    static public readonly TraitDef Focus = new("Attention")
    {
        //NameNegative = "Absent minded",
        NameNegative = "Distracted",
        NamePositive = "Focused"
    };
    public static readonly TraitDef Thoughtfulness = new("Thoughtfulness")
    {
        NameNegative = "Inconsiderate",
        NamePositive = "Thoughtful"
    };
    static public readonly TraitDef Diligence = new("Diligence")
    {
        NameNegative = "Lazy",
        NamePositive = "Diligent"
    };
    //static public readonly TraitDef Composure = new TraitDef("Composure")
    static public readonly TraitDef Temperament = new("Composure")
    {
        NameNegative = "Nervous",
        NamePositive = "Calm"
    };
    static public readonly TraitDef Caution = new("Caution") // risk tolerance
    {
        NameNegative = "Reckless",
        NamePositive = "Risk-averse" //cautious
    };
    static public readonly TraitDef Aggression = new("Aggression") // risk tolerance
    {
        NameNegative = "Hot-Tempered",
        NamePositive = "Pacifist" //cautious
    };
    ////static public readonly TraitDef Activity = new TraitDef("Activity")
    //static public readonly TraitDef Industriousness = new TraitDef("Industriousness")
    //{
    //    NameNegative = "Lazy",
    //    //NamePositive = "Athletic",
    //    NamePositive = "Hardworking",
    //    Description = "Affects how many items the actor will decide to carry during hauling tasks, depending on their weight. Also determines the stamina threshold below wich he won't start any new tasks."
    //};
    //static public readonly TraitDef Activity = new TraitDef("Activity")
    static public readonly TraitDef Drive = new("Drive")
    {
        NameNegative = "Unmotivated",
        NamePositive = "Driven",
    };
    static public readonly TraitDef Activity = new("Activity")
    {
        NameNegative = "Sluggish", //Lethargic
        NamePositive = "Hyperactive",
    };
    /// <summary>
    /// Affects the range of which the actor will search for opportunistic hauls
    /// </summary>
    static public readonly TraitDef Deliberation = new("Planning")
    {
        NameNegative = "Hasty",
        //NamePositive = "Thorough",
        NamePositive = "Methodical",
        Description = "Affects the range of which the actor will search for opportunistic hauls."
    };
    static public readonly TraitDef Resilience = new("Resilience")
    {
        //NameNegative = "Oversensitive",
        NameNegative = "Sensitive",
        NamePositive = "Thick-skinned",
        Description = "Affects how fast mood changes."
    };
    static public readonly TraitDef Manners = new("Manners")
    {
        NameNegative = "Rude",
        NamePositive = "Polite"
    };
    static public readonly TraitDef Selflessness = new("Selflessness")
    {
        NameNegative = "Manipulative",
        NamePositive = "Altruistic"
    };
    // empathy
    static public readonly TraitDef Sociability = new("Sociability", typeof(TraitWorker_Introvert))
    {
        NameNegative = "Extrovert",
        NamePositive = "Introvert"
    };

    static TraitDefOf()
        => Def.Register(typeof(TraitDefOf));
}