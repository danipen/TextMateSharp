namespace TextMateSharp.Grammars
{
    /// <summary>
    /// Tells whether tokenizing a line ran out of time. The <see cref="ITokenizeLineResult"/> and
    /// <see cref="ITokenizeLineResult2"/> that a grammar loaded by <see cref="Registry.Registry"/> returns implement
    /// it: <c>if (result is ITokenizeLineStoppedEarly status &amp;&amp; status.StoppedEarly)</c>.
    /// </summary>
    /// <remarks>
    /// It is an interface of its own, rather than a member of the result interfaces, so that existing
    /// implementations of those interfaces keep compiling and loading.
    /// </remarks>
    public interface ITokenizeLineStoppedEarly
    {
        /// <summary>
        /// Whether tokenizing stopped before the end of the line because it reached the time limit given to
        /// <see cref="IGrammar.TokenizeLine(LineText, IStateStack, System.TimeSpan)"/> or
        /// <see cref="IGrammar.TokenizeLine2(LineText, IStateStack, System.TimeSpan)"/>. Always <c>false</c>
        /// without a time limit (<see cref="System.TimeSpan.MaxValue"/>).
        /// </summary>
        /// <remarks>
        /// <para>
        /// When <c>true</c>, the result holds only the tokens found before tokenizing stopped:
        /// <see cref="ITokenizeLineResult.Tokens"/> has none for the rest of the line, and the last of
        /// <see cref="ITokenizeLineResult2.Tokens"/> runs to the end of the line. When it stopped before the first
        /// token, a single token covers the whole line. The result's <c>RuleStack</c> is the state where tokenizing
        /// stopped, in the middle of the line, not the state at its end, so it isn't a valid <c>prevState</c> for the
        /// next line. This is what vscode-textmate returns.
        /// </para>
        /// <para>
        /// To get the right tokens, tokenize the line again with the same <c>prevState</c> and more time. To go on
        /// without them, keep the partial tokens and carry on with the <c>prevState</c> given for this line, as
        /// VS Code does; the lines after it may then be tokenized in the wrong state.
        /// </para>
        /// <para>
        /// The time includes compiling the grammar's patterns, which happens on the first lines that reach them, so
        /// a line can stop early the first time and not when it is tokenized again.
        /// </para>
        /// </remarks>
        bool StoppedEarly { get; }
    }
}
