namespace TextMateSharp.Grammars
{
    /// <summary>
    /// The result of <see cref="IGrammar.TokenizeLine2(LineText, IStateStack, System.TimeSpan)"/>. With a time limit,
    /// check <see cref="ITokenizeLineStoppedEarly.StoppedEarly"/>, which the result also implements, before using
    /// <see cref="RuleStack"/>.
    /// </summary>
    public interface ITokenizeLineResult2
    {
        int[] Tokens { get; }

        /// <summary>
        /// The state to pass on as <c>prevState</c> when tokenizing the next line, unless tokenizing stopped early
        /// (<see cref="ITokenizeLineStoppedEarly.StoppedEarly"/>).
        /// </summary>
        IStateStack RuleStack { get; }
    }
}