namespace DbmlParser
{
    public enum TableKeyType
    {
        KeyLess,
        OneKey,
        CompositeKey
    }

    public enum FluentRequirement
    {
        HasNoKey,
        CompositeKey,
        TypeConverter,
        ForeignKey,
    }

    public enum Cardinality
    {
        One,
    }
}
