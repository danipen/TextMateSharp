using System;
using System.Linq;

using NUnit.Framework;

namespace TextMateSharp.Grammars.Tests
{
    [TestFixture]
    public class XmlGrammarTests
    {
        private IGrammar _grammar;

        [SetUp]
        public void SetUp()
        {
            var options = new RegistryOptions(ThemeName.DarkPlus);
            var registry = new Registry.Registry(options);
            _grammar = registry.LoadGrammar(options.GetScopeByLanguageId("xml"));
            Assert.That(_grammar, Is.Not.Null);
        }

        [TestCase("<!-- a comment -->", "<!--", "comment.block.xml")]
        [TestCase("<!-- a comment -->", "a comment", "comment.block.xml")]
        [TestCase("<!-- a comment -->", "-->", "comment.block.xml")]
        [TestCase("<!-- a comment -->", "<!--", "punctuation.definition.comment.xml")]
        [TestCase("<!-- a comment -->", "-->", "punctuation.definition.comment.xml")]
        [TestCase("<%-- a comment --%>", "<%--", "comment.block.xml")]
        [TestCase("<%-- a comment --%>", "a comment", "comment.block.xml")]
        [TestCase("<%-- a comment --%>", "--%>", "comment.block.xml")]
        [TestCase("<%-- a comment --%>", "<%--", "punctuation.definition.comment.xml")]
        [TestCase("<%-- a comment --%>", "--%>", "punctuation.definition.comment.xml")]
        public void Tokenizes_Xml_Comment_With_Expected_Scope(string line, string text, string scope)
        {
            AssertScope(_grammar.TokenizeLine(line), line, text, scope);
        }

        [Test]
        public void Keeps_The_Comment_Scope_Across_Lines()
        {
            string[] lines =
            {
                "<root>",
                "  <!-- first line",
                "  second line -->",
                "  <child />",
                "</root>"
            };

            IStateStack state = null;
            ITokenizeLineResult[] results = new ITokenizeLineResult[lines.Length];
            for (int i = 0; i < lines.Length; i++)
            {
                results[i] = _grammar.TokenizeLine(lines[i], state, TimeSpan.MaxValue);
                state = results[i].RuleStack;
            }

            AssertScope(results[1], lines[1], "first line", "comment.block.xml");
            AssertScope(results[2], lines[2], "second line", "comment.block.xml");
            AssertScope(results[2], lines[2], "-->", "punctuation.definition.comment.xml");
            Assert.That(results[3].Tokens.SelectMany(token => token.Scopes),
                Does.Not.Contain("comment.block.xml"));
        }

        private static void AssertScope(ITokenizeLineResult result, string line, string text, string scope)
        {
            int start = line.IndexOf(text, StringComparison.Ordinal);
            Assert.That(start, Is.GreaterThanOrEqualTo(0));
            for (int i = start; i < start + text.Length; i++)
            {
                var token = result.Tokens.Single(t => t.StartIndex <= i && i < t.EndIndex);
                Assert.That(token.Scopes, Does.Contain(scope), $"Scope of '{text}' at offset {i} in '{line}'");
            }
        }
    }
}
