namespace KyudoOnLine.Model
{
    public static class GradeOptions
    {
        public static readonly List<string> All = new() { "E", "D", "C", "B", "A" };

        public static readonly Dictionary<string, int> GradeToValue = new()
    {
        { "E", 1 },
        { "D", 2 },
        { "C", 3 },
        { "B", 4 },
        { "A", 5 }
    };

        public static readonly Dictionary<int, string> ValueToGrade = GradeToValue
            .ToDictionary(kvp => kvp.Value, kvp => kvp.Key);
    }

}
