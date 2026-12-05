namespace Project1.Core.Systems.Attributes
{
    static class AttributeDefOf
    {
        public static readonly AttributeDef Strength = new("Strength", typeof(Attribute_Strength));
        public static readonly AttributeDef Intelligence = new("Intelligence", typeof(Attribute_Intelligence));
        public static readonly AttributeDef Dexterity = new("Dexterity", typeof(Attribute_Dexterity));
        public static readonly AttributeDef Perception = new("Perception", typeof(Attribute_Perception));
        static AttributeDefOf()
        {
            Def.Register(typeof(AttributeDefOf));
        }
    }
}
