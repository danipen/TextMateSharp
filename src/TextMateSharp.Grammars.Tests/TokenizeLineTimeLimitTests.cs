using System;
using System.Linq;

using NUnit.Framework;

namespace TextMateSharp.Grammars.Tests
{
    [TestFixture]
    public class TokenizeLineTimeLimitTests
    {
        private const string Line = "/* one */ int x;";

        // Tokenizing checks the time before each match. On a cold grammar the first match compiles the C++ grammar's
        // root patterns, which takes tens of milliseconds, so the check after it always finds the millisecond gone,
        // while the check before it comes within a microsecond of reading the clock. So the line stops right after
        // its first match, the comment's "/*", however fast or slow the machine is.
        private static readonly TimeSpan ShortLimit = TimeSpan.FromMilliseconds(1);
        private static readonly TimeSpan GenerousLimit = TimeSpan.FromMinutes(1);

        [Test]
        public void TokenizeLine_Stops_Early_On_A_Cold_Grammar_With_A_Short_Limit()
        {
            ITokenizeLineResult result = LoadColdGrammar().TokenizeLine(Line, null, ShortLimit);

            Assert.That(StoppedEarly(result), Is.True);
        }

        [Test]
        public void TokenizeLine2_Stops_Early_On_A_Cold_Grammar_With_A_Short_Limit()
        {
            ITokenizeLineResult2 result = LoadColdGrammar().TokenizeLine2(Line, null, ShortLimit);

            Assert.That(StoppedEarly(result), Is.True);
        }

        [Test]
        public void TokenizeLine_Does_Not_Stop_Early_On_A_Cold_Grammar_With_A_Generous_Limit()
        {
            ITokenizeLineResult result = LoadColdGrammar().TokenizeLine(Line, null, GenerousLimit);
            ITokenizeLineResult unlimited = LoadColdGrammar().TokenizeLine(Line);

            Assert.That(StoppedEarly(result), Is.False);
            Assert.That(StoppedEarly(unlimited), Is.False);
            Assert.That(Describe(result.Tokens), Is.EqualTo(Describe(unlimited.Tokens)));
        }

        [Test]
        public void TokenizeLine2_Does_Not_Stop_Early_On_A_Cold_Grammar_With_A_Generous_Limit()
        {
            ITokenizeLineResult2 result = LoadColdGrammar().TokenizeLine2(Line, null, GenerousLimit);
            ITokenizeLineResult2 unlimited = LoadColdGrammar().TokenizeLine2(Line);

            Assert.That(StoppedEarly(result), Is.False);
            Assert.That(StoppedEarly(unlimited), Is.False);
            Assert.That(result.Tokens, Is.EqualTo(unlimited.Tokens));
        }

        [Test]
        public void TokenizeLine_Stopped_Early_Returns_The_Tokens_And_State_Where_It_Stopped()
        {
            IGrammar grammar = LoadColdGrammar();

            ITokenizeLineResult stopped = grammar.TokenizeLine(Line, null, ShortLimit);
            ITokenizeLineResult full = grammar.TokenizeLine(Line, null, TimeSpan.MaxValue);

            Assert.That(StoppedEarly(stopped), Is.True);
            Assert.That(StoppedEarly(full), Is.False);

            // As in vscode-textmate: the tokens found before the stop, and the rule stack at the stop, inside the
            // comment that "/*" opened, not the state at the end of the line, where the comment is closed.
            Assert.That(Describe(stopped.Tokens), Is.EqualTo(new[] { "0-2 punctuation.definition.comment.begin.cpp" }));
            Assert.That(Describe(full.Tokens).Take(stopped.Tokens.Length), Is.EqualTo(Describe(stopped.Tokens)));
            Assert.That(stopped.RuleStack, Is.Not.EqualTo(full.RuleStack));
            Assert.That(ScopesOf("int y;", stopped.RuleStack, grammar), Does.Contain("comment.block.cpp"));
            Assert.That(ScopesOf("int y;", full.RuleStack, grammar), Does.Not.Contain("comment.block.cpp"));
        }

        [Test]
        public void TokenizeLine2_Stopped_Early_Returns_The_Tokens_And_State_Where_It_Stopped()
        {
            IGrammar grammar = LoadColdGrammar();

            ITokenizeLineResult2 stopped = grammar.TokenizeLine2(Line, null, ShortLimit);
            ITokenizeLineResult2 full = grammar.TokenizeLine2(Line, null, TimeSpan.MaxValue);

            Assert.That(StoppedEarly(stopped), Is.True);
            Assert.That(StoppedEarly(full), Is.False);

            // One token, "/*", which runs to the end of the line, since binary tokens have no end.
            Assert.That(stopped.Tokens, Is.EqualTo(full.Tokens.Take(2)));
            Assert.That(stopped.RuleStack, Is.Not.EqualTo(full.RuleStack));
            Assert.That(ScopesOf("int y;", stopped.RuleStack, grammar), Does.Contain("comment.block.cpp"));
        }

        [Test]
        public void Line_Stopped_Early_Retried_From_The_Same_State_Gives_The_Full_Result()
        {
            string[] lines = { Line, "int y;" };
            IGrammar expectedGrammar = LoadColdGrammar();
            ITokenizeLineResult expectedFirst = expectedGrammar.TokenizeLine(lines[0], null, TimeSpan.MaxValue);
            ITokenizeLineResult expectedSecond = expectedGrammar.TokenizeLine(lines[1], expectedFirst.RuleStack,
                TimeSpan.MaxValue);

            IGrammar grammar = LoadColdGrammar();
            ITokenizeLineResult stopped = grammar.TokenizeLine(lines[0], null, ShortLimit);
            Assert.That(StoppedEarly(stopped), Is.True);

            ITokenizeLineResult retried = grammar.TokenizeLine(lines[0], null, GenerousLimit);
            Assert.That(StoppedEarly(retried), Is.False);
            Assert.That(Describe(retried.Tokens), Is.EqualTo(Describe(expectedFirst.Tokens)));

            ITokenizeLineResult second = grammar.TokenizeLine(lines[1], retried.RuleStack, GenerousLimit);
            Assert.That(StoppedEarly(second), Is.False);
            Assert.That(Describe(second.Tokens), Is.EqualTo(Describe(expectedSecond.Tokens)));
        }

        private static bool StoppedEarly(object result)
        {
            Assert.That(result, Is.InstanceOf<ITokenizeLineStoppedEarly>());
            return ((ITokenizeLineStoppedEarly)result).StoppedEarly;
        }

        private static IGrammar LoadColdGrammar()
        {
            RegistryOptions options = new RegistryOptions(ThemeName.DarkPlus);
            IGrammar grammar = new Registry.Registry(options).LoadGrammar(options.GetScopeByLanguageId("cpp"));
            Assert.That(grammar, Is.Not.Null);
            return grammar;
        }

        private static string[] Describe(IToken[] tokens)
        {
            return tokens.Select(token => $"{token.StartIndex}-{token.EndIndex} {token.Scopes.Last()}").ToArray();
        }

        private static string[] ScopesOf(string line, IStateStack state, IGrammar grammar)
        {
            return grammar.TokenizeLine(line, state, TimeSpan.MaxValue).Tokens
                .SelectMany(token => token.Scopes)
                .Distinct()
                .ToArray();
        }
    }
}
