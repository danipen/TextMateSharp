using System.Collections.Generic;
using System.IO;
using System.Linq;

using NUnit.Framework;

using TextMateSharp.Grammars;
using TextMateSharp.Internal.Grammars.Reader;
using TextMateSharp.Internal.Types;
using TextMateSharp.Registry;
using TextMateSharp.Tests.Resources;
using TextMateSharp.Themes;

namespace TextMateSharp.Tests.Internal.Grammars.Reader
{
    class GrammarReaderTests
    {
        [Test]
        public void Read_Csharp_Grammar_Should_Not_Throw_Any_Exception()
        {
            using (Stream ms = ResourceReader.OpenStream("csharp.tmLanguage.json"))
            using (StreamReader reader = new StreamReader(ms))
            {
                IRawGrammar grammar = GrammarReader.ReadGrammarSync(reader);
                Assert.AreEqual("source.cs", grammar.GetScopeName());
            }
        }

        [Test]
        public void Read_Csharp_Grammar_Should_Be_Well_Formed()
        {
            using (Stream ms = GenerateStreamFromString(_json))
            using (StreamReader reader = new StreamReader(ms))
            {
                IRawGrammar grammar = GrammarReader.ReadGrammarSync(reader);

                Assert.IsNotNull(grammar);
                Assert.AreEqual("C#", grammar.GetName());
                Assert.AreEqual("source.cs", grammar.GetScopeName());

                ICollection<IRawRule> patterns = grammar.GetPatterns();

                Assert.AreEqual(2, patterns.Count);

                int i = 0;
                foreach (IRawRule pattern in patterns)
                {
                    switch (i)
                    {
                        case 0:
                            Assert.AreEqual("#preprocessor", pattern.GetInclude());
                            break;

                        case 1:
                            Assert.AreEqual("#comment", pattern.GetInclude());
                            break;
                    }

                    i++;
                }

                IRawRepository repository = grammar.GetRepository();

                IRawRule rule = repository.GetProp("extern-alias-directive");
                Assert.AreEqual("[beginregex]+", rule.GetBegin());
                Assert.AreEqual("[endregexp]+", rule.GetEnd());

                IRawCaptures captures = rule.GetBeginCaptures();

                IRawRule capture1 = captures.GetCapture("1");
                IRawRule capture2 = captures.GetCapture("2");

                Assert.AreEqual(
                    "keyword.other.extern.cs",
                    capture1.GetName());
                Assert.AreEqual(
                    "keyword.other.alias.cs",
                    capture2.GetName());
            }
        }

        [TestCase("true", true)]
        [TestCase("1", true)]
        [TestCase("false", false)]
        [TestCase("0", false)]
        public void Read_ApplyEndPatternLast(string value, bool expected)
        {
            IRawGrammar grammar = ReadApplyEndPatternLastGrammar(value);

            Assert.AreEqual(expected, grammar.GetPatterns().Single().IsApplyEndPatternLast());
        }

        [TestCase("true", "child")]
        [TestCase("1", "child")]
        [TestCase("false", "block")]
        [TestCase("0", "block")]
        public void ApplyEndPatternLast_Should_Let_A_Child_Pattern_Win_A_Tie_With_The_End_Pattern(
            string value, string scopeAtTie)
        {
            IRawGrammar rawGrammar = ReadApplyEndPatternLastGrammar(value);
            IGrammar grammar = new Registry.Registry(new SingleGrammarRegistry(rawGrammar)).LoadGrammar("source.test");

            // The end pattern \} and the child pattern \}x both match at index 2
            IToken atTie = grammar.TokenizeLine("{a}x}").Tokens.Single(token => token.StartIndex == 2);

            Assert.AreEqual(scopeAtTie, atTie.Scopes[atTie.Scopes.Count - 1]);
        }

        [Test]
        public void Read_Numbers_And_Booleans()
        {
            using (Stream ms = GenerateStreamFromString(
                "{ \"scopeName\": \"source.test\", \"fileTypes\": [ \"a\", 1, 2.5, true, false ] }"))
            using (StreamReader reader = new StreamReader(ms))
            {
                IRawGrammar grammar = GrammarReader.ReadGrammarSync(reader);

                CollectionAssert.AreEqual(
                    new object[] { "a", 1, 2.5f, true, false },
                    (ICollection<object>)((IDictionary<string, object>)grammar)["fileTypes"]);
            }
        }

        [Test]
        [SetCulture("de-DE")]
        public void Read_Numbers_With_A_Decimal_Comma_Culture()
        {
            using (Stream ms = GenerateStreamFromString("{ \"scopeName\": \"source.test\", \"values\": [ 2.5, 1000 ] }"))
            using (StreamReader reader = new StreamReader(ms))
            {
                IRawGrammar grammar = GrammarReader.ReadGrammarSync(reader);

                CollectionAssert.AreEqual(
                    new object[] { 2.5f, 1000 },
                    (ICollection<object>)((IDictionary<string, object>)grammar)["values"]);
            }
        }

        static IRawGrammar ReadApplyEndPatternLastGrammar(string value)
        {
            string json = @"{
                'scopeName': 'source.test',
                'patterns': [
                    {
                        'name': 'block',
                        'begin': '\\{',
                        'end': '\\}',
                        'applyEndPatternLast': VALUE,
                        'patterns': [ { 'match': '\\}x', 'name': 'child' } ]
                    }
                ]
            }".Replace("'", "\"").Replace("VALUE", value);

            using (Stream ms = GenerateStreamFromString(json))
            using (StreamReader reader = new StreamReader(ms))
            {
                return GrammarReader.ReadGrammarSync(reader);
            }
        }

        class SingleGrammarRegistry : IRegistryOptions
        {
            private readonly IRawGrammar _grammar;
            private readonly RegistryOptions _themes = new RegistryOptions(ThemeName.DarkPlus);

            public SingleGrammarRegistry(IRawGrammar grammar)
            {
                _grammar = grammar;
            }

            public IRawGrammar GetGrammar(string scopeName) =>
                scopeName == _grammar.GetScopeName() ? _grammar : null;

            public ICollection<string> GetInjections(string scopeName) => null;

            public IRawTheme GetTheme(string scopeName) => _themes.GetTheme(scopeName);

            public IRawTheme GetDefaultTheme() => _themes.GetDefaultTheme();
        }

        static Stream GenerateStreamFromString(string s)
        {
            var stream = new MemoryStream();
            var writer = new StreamWriter(stream);
            writer.Write(s);
            writer.Flush();
            stream.Position = 0;
            return stream;
        }

        static string _json =
            @"{
                'name': 'C#',
                'scopeName': 'source.cs',
                'patterns': [
                    {
                        'include': '#preprocessor'
                    },
                    {
                        'include': '#comment'
                    }
                ],
                'repository': {
                      'extern-alias-directive': {
                          'begin': '[beginregex]+',
                          'beginCaptures': {
                              '1': {
                                  'name': 'keyword.other.extern.cs'
                              },
                              '2': {
                                  'name': 'keyword.other.alias.cs'
                              }
                            },
                            'end': '[endregexp]+'
                      }
                }
            }".Replace("'", "\"");
    }
}
