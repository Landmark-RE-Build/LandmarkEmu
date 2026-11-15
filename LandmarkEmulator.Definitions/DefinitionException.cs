// DefinitionException.cs: the one error type of the definitions library (a bad kind declaration, file or manifest).

namespace LandmarkEmulator.Definitions
{
    /// <summary>
    /// A definition that cannot be used: a kind declaration that breaks the rules, a file that does not parse or
    /// does not match its kind, duplicate keys, a stale manifest. The message names the kind, the file and, where it
    /// applies, the entry, so a failed load says exactly what to fix. A load that throws this changes nothing (the
    /// caller keeps what it had).
    /// </summary>
    public sealed class DefinitionException : Exception
    {
        public DefinitionException(string message) : base(message) { }

        public DefinitionException(string message, Exception inner) : base(message, inner) { }
    }
}
