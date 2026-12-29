namespace TheFipster.Aviation.FlightCli.Abstractions
{
    public interface ICommand
    {
        /// <summary>
        /// The settings the command uses, including those of the commands it starts. They are checked before it runs.
        /// </summary>
        IEnumerable<Setting> RequiredSettings { get; }
    }

    public interface ICommand<T> : ICommand where T : CommandOptions
    {
        void Run(T options, Settings settings);
    }

    public interface ICommand<T, Tr> : ICommand where T : CommandOptions
    {
        Tr Run(T options, Settings settings);
    }
}
