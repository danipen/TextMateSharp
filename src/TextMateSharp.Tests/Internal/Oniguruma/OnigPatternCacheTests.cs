using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

using NUnit.Framework;
using TextMateSharp.Grammars;
using TextMateSharp.Internal.Grammars.Reader;
using TextMateSharp.Internal.Oniguruma;
using TextMateSharp.Internal.Types;
using TextMateSharp.Registry;
using TextMateSharp.Themes;

namespace TextMateSharp.Tests.Internal.Oniguruma
{
    [TestFixture]
    public class OnigPatternCacheTests
    {
        [Test]
        public void Scanner_KeepsTheParsedPatterns()
        {
            // arrange
            OnigPatternCache cache = new OnigPatternCache();

            // act
            _ = new OnigScanner(new[] { "a+", "b" }, null, cache);

            // assert
            Assert.AreEqual(2, cache.Count);
            Assert.IsNotNull(cache.Get("a+", out bool isCached));
            Assert.IsTrue(isCached);
        }

        [Test]
        public void ScannerFromTheCache_MatchesAsOneThatParsedItsPatterns()
        {
            // arrange
            OnigPatternCache cache = new OnigPatternCache();
            _ = new OnigScanner(new[] { "b", "(a)+" }, null, cache);

            // act
            OnigScanner cached = new OnigScanner(new[] { "(a)+", "b" }, null, cache);
            OnigScanner parsed = new OnigScanner(new[] { "(a)+", "b" });

            // assert
            Assert.AreEqual(2, cache.Count);
            foreach (int offset in new[] { 0, 3, 5 })
            {
                Assert.AreEqual(Describe(parsed.FindNextMatchSync("xxbaab", offset)), Describe(cached.FindNextMatchSync("xxbaab", offset)));
            }
        }

        [Test]
        public void InvalidPatternFromTheCache_StillThrowsWhenTheSearchReachesIt()
        {
            // arrange
            OnigPatternCache cache = new OnigPatternCache();
            _ = new OnigScanner(new[] { "(", "x" }, null, cache);

            // act
            OnigScanner scanner = new OnigScanner(new[] { "(", "x" }, null, cache);

            // assert
            Assert.IsNull(cache.Get("(", out bool isCached));
            Assert.IsTrue(isCached);
            ArgumentException error = Assert.Throws<ArgumentException>(() => scanner.FindNextMatchSync("x", 0));
            StringAssert.Contains("(", error.Message);
        }

        [Test]
        public void PatternNotCacheable_IsNotKept()
        {
            // arrange
            OnigPatternCache cache = new OnigPatternCache();

            // act
            OnigScanner scanner = new OnigScanner(new[] { "a", "b" }, new[] { true, false }, cache);

            // assert
            Assert.AreEqual(1, cache.Count);
            cache.Get("b", out bool isCached);
            Assert.IsFalse(isCached);
            Assert.AreEqual(1, scanner.FindNextMatchSync("b", 0).GetIndex());
        }

        [Test]
        public void Grammar_KeepsItsPatternsButNotEndsResolvedFromBackReferences()
        {
            // arrange
            const string json = @"{
                ""scopeName"": ""source.heredoc"",
                ""patterns"": [
                    { ""begin"": ""<<(\\w+)"", ""end"": ""^\\1$"", ""name"": ""string.heredoc"" },
                    { ""match"": ""\\d+"", ""name"": ""constant.numeric"" }
                ]
            }";
            TextMateSharp.Internal.Grammars.Grammar grammar = (TextMateSharp.Internal.Grammars.Grammar)new Registry.Registry(new Options(json)).LoadGrammar("source.heredoc");
            List<string> scopes = new List<string>();

            // act
            IStateStack state = null;
            foreach (string line in new[] { "1 <<ABC", "2", "ABC", "<<DEF", "DEF", "3" })
            {
                ITokenizeLineResult result = grammar.TokenizeLine(line, state, TimeSpan.MaxValue);
                state = result.RuleStack;
                scopes.Add(string.Join(" ", result.Tokens[result.Tokens.Length - 1].Scopes));
            }

            // assert
            CollectionAssert.AreEqual(new[]
            {
                "source.heredoc string.heredoc",
                "source.heredoc string.heredoc",
                "source.heredoc string.heredoc",
                "source.heredoc string.heredoc",
                "source.heredoc string.heredoc",
                "source.heredoc constant.numeric",
            }, scopes);
            Assert.IsNotNull(grammar.PatternCache.Get("\\d+", out bool isCached));
            Assert.IsTrue(isCached);
            grammar.PatternCache.Get("^ABC$", out isCached);
            Assert.IsFalse(isCached);
            grammar.PatternCache.Get("^DEF$", out isCached);
            Assert.IsFalse(isCached);
        }

        private static string Describe(IOnigNextMatchResult result)
        {
            if (result == null)
            {
                return "no match";
            }

            StringBuilder text = new StringBuilder().Append(result.GetIndex());
            foreach (OnigCaptureIndex capture in result.GetCaptureIndices())
            {
                text.Append(' ').Append(capture.Start).Append('-').Append(capture.End);
            }
            return text.ToString();
        }

        private sealed class Options : IRegistryOptions
        {
            private readonly IRawGrammar _grammar;

            internal Options(string json)
            {
                using StreamReader reader = new StreamReader(new MemoryStream(Encoding.UTF8.GetBytes(json)));
                _grammar = GrammarReader.ReadGrammarSync(reader);
            }

            public IRawGrammar GetGrammar(string scopeName) => scopeName == "source.heredoc" ? _grammar : null;

            public ICollection<string> GetInjections(string scopeName) => null;

            public IRawTheme GetTheme(string scopeName) => null;

            public IRawTheme GetDefaultTheme() => EmptyTheme.Instance;
        }

        private sealed class EmptyTheme : IRawTheme
        {
            internal static readonly EmptyTheme Instance = new EmptyTheme();

            public string GetName() => "none";
            public string GetInclude() => null;
            public ICollection<IRawThemeSetting> GetSettings() => new List<IRawThemeSetting>();
            public ICollection<IRawThemeSetting> GetTokenColors() => new List<IRawThemeSetting>();
            public ICollection<KeyValuePair<string, object>> GetGuiColors() => new List<KeyValuePair<string, object>>();
        }
    }
}
