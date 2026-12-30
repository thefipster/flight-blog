namespace TheFipster.Aviation.OutputComparison
{
    /// <summary>
    /// The comparison can't be made, for a reason the pilot can do something about.
    /// </summary>
    public class ComparisonException(string message) : Exception(message) { }
}
