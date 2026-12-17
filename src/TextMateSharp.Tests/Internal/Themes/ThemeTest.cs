using NUnit.Framework;
using System.Collections.Generic;
using System.IO;
using System.Text;
using TextMateSharp.Grammars;
using TextMateSharp.Internal.Grammars;
using TextMateSharp.Internal.Grammars.Reader;
using TextMateSharp.Internal.Themes.Reader;
using TextMateSharp.Internal.Types;
using TextMateSharp.Registry;
using TextMateSharp.Tests.Resources;
using TextMateSharp.Themes;

namespace TextMateSharp.Tests.Internal.Themes
{
    class ThemeTest
    {
        [Test]
        public void More_Specific_Rules_Should_Be_First()
        {
            IRegistryOptions registryOptions = new TestRegistry();

            Theme theme = Theme.CreateFromRawTheme(
                registryOptions.GetDefaultTheme(),
                registryOptions);

            var rules = theme.Match(new[] { "keyword.control" });

            Assert.AreEqual(
                "#C586C0",
                theme.GetColor(rules[0].foreground));
        }

        [Test]
        public void Rules_Defined_First_Should_Be_More_Specific()
        {
            IRegistryOptions registryOptions = new TestRegistry();

            Theme theme = Theme.CreateFromRawTheme(
                registryOptions.GetDefaultTheme(),
                registryOptions);

            var rules = theme.Match(new[]
            {
                "keyword.control.directive.include.c",
                "meta.preprocessor.include.c"
            });

            Assert.AreEqual(
                "#C586C0",
                theme.GetColor(rules[0].foreground));
        }

        [Test]
        public void Php_Variable_Should_Be_Colored()
        {
            IRegistryOptions registryOptions = new TestRegistry();

            Theme theme = Theme.CreateFromRawTheme(
                registryOptions.GetDefaultTheme(),
                registryOptions);

            var rules = theme.Match(new[]
            {
                "string.quoted.double.php",
                "variable.other.php"
            });

            Assert.AreEqual(
                "#9CDCFE",
                theme.GetColor(rules[0].foreground));
        }

        [Test]
        public void Main_Theme_Rules_Should_Be_More_Specific()
        {
            IRegistryOptions registryOptions = new TestRegistry();

            Theme theme = Theme.CreateFromRawTheme(
                registryOptions.GetDefaultTheme(),
                registryOptions);

            var rules = theme.Match(new[]
            {
                "meta.embedded.block.html",
                "comment.line.double-slash.js"
            });

            Assert.AreEqual(
                "#6A9955",
                theme.GetColor(rules[0].foreground));
        }

        [Test]
        public void Colored_Rules_Should_Be_Returned_First()
        {
            IRegistryOptions registryOptions = new TestRegistry();

            Theme theme = Theme.CreateFromRawTheme(
                registryOptions.GetDefaultTheme(),
                registryOptions);

            var rules = theme.Match(new[]
            {
                "text.html.basic" ,
                "meta.embedded.block.html",
                "source.js",
                "comment.line.double-slash.js",
                "punctuation.definition.comment.js"
            });

            Assert.AreEqual(
                "#6A9955",
                theme.GetColor(rules[0].foreground));
        }

        [Test]
        public void Json_Key_Should_Be_Colored()
        {
            IRegistryOptions registryOptions = new TestRegistry();

            Theme theme = Theme.CreateFromRawTheme(
                registryOptions.GetDefaultTheme(),
                registryOptions);

            var rules = theme.Match(new[]
            {
                "source.json",
                "meta.structure.dictionary.json",
                "string.json",
                "support.type.property-name.json"
            });

            string color = theme.GetColor(rules[0].foreground);

            Assert.AreEqual(
                "#9CDCFE",
                color);
        }

        [Test]
        public void Script_Tag_Should_Be_Colored()
        {
            IRegistryOptions registryOptions = new TestRegistry();

            Theme theme = Theme.CreateFromRawTheme(
                registryOptions.GetDefaultTheme(),
                registryOptions);

            var rules = theme.Match(new[]
            {
                "text.html.basic",
                "meta.embedded.block.html",
                "meta.tag.metadata.script.start.html",
                "entity.name.tag.html"
            });

            Assert.AreEqual(
                "#569CD6",
                theme.GetColor(rules[0].foreground));
        }

        [TestCase("keyword")]
        [TestCase("keyword.other")]
        public void Included_Theme_Rule_Should_Be_First_When_The_Theme_Only_Styles_More_Specific_Scopes(string scope)
        {
            // dark_plus.json styles keyword.control and keyword.other.using, but not keyword or
            // keyword.other; its include, dark_vs.json, styles keyword
            IRegistryOptions registryOptions = new TestRegistry();

            Theme theme = Theme.CreateFromRawTheme(
                registryOptions.GetDefaultTheme(),
                registryOptions);

            var rules = theme.Match(new[] { scope });

            Assert.AreEqual(
                "#569CD6",
                theme.GetColor(rules[0].foreground));
        }

        [Test]
        public void Theme_Rule_Should_Still_Come_Before_Included_Theme_Rule()
        {
            IRegistryOptions registryOptions = new TestRegistry();

            Theme theme = Theme.CreateFromRawTheme(
                registryOptions.GetDefaultTheme(),
                registryOptions);

            var rules = theme.Match(new[] { "keyword.control" });

            Assert.AreEqual(
                "#C586C0",
                theme.GetColor(rules[0].foreground));
            Assert.AreEqual(
                "#569CD6",
                theme.GetColor(rules[1].foreground));
        }

        [Test]
        public void Rule_Setting_Only_Font_Style_Should_Be_Returned_For_Its_Exact_Scope()
        {
            // dark_vs.json: markup.italic sets an italic font style and no color
            IRegistryOptions registryOptions = new TestRegistry();

            Theme theme = Theme.CreateFromRawTheme(
                registryOptions.GetDefaultTheme(),
                registryOptions);

            var rules = theme.Match(new[] { "markup.italic" });

            Assert.AreEqual(FontStyle.Italic, rules[0].fontStyle);
        }

        [Test]
        public void Scope_Styled_Only_By_Included_Theme_Should_Get_Its_Color_When_Tokenized()
        {
            const string grammar = @"{
                ""scopeName"": ""source.theme-test"",
                ""patterns"": [
                    { ""match"": ""\\bkw\\b"", ""name"": ""keyword"" },
                    { ""match"": ""\\bother\\b"", ""name"": ""keyword.other"" },
                    { ""match"": ""\\bcontrol\\b"", ""name"": ""keyword.control"" }
                ]
            }";

            Registry.Registry registry = new Registry.Registry(new TestRegistry(grammar));
            IGrammar g = registry.LoadGrammar("source.theme-test");
            Theme theme = registry.GetTheme();

            const string line = "kw other control";
            ITokenizeLineResult2 result = g.TokenizeLine2(line);

            Assert.AreEqual("#569CD6", ForegroundAt(theme, result, line.IndexOf("kw")));
            Assert.AreEqual("#569CD6", ForegroundAt(theme, result, line.IndexOf("other")));
            Assert.AreEqual("#C586C0", ForegroundAt(theme, result, line.IndexOf("control")));
        }

        static string ForegroundAt(Theme theme, ITokenizeLineResult2 result, int offset)
        {
            for (int i = 0; i < result.Tokens.Length; i += 2)
            {
                if (result.Tokens[i] == offset)
                {
                    return theme.GetColor(
                        EncodedTokenAttributes.GetForeground(result.Tokens[i + 1]));
                }
            }

            Assert.Fail("No token starts at " + offset);
            return null;
        }

        class TestRegistry : IRegistryOptions
        {
            private readonly string _testGrammar;

            public TestRegistry(string testGrammar = null)
            {
                _testGrammar = testGrammar;
            }

            public IRawTheme GetTheme(string scopeName)
            {
                if (scopeName == "./dark_vs.json")
                    scopeName = "dark_vs.json";

                using var stream = ResourceReader.OpenStream(scopeName);
                using var reader = new StreamReader(stream);
                return ThemeReader.ReadThemeSync(reader);
            }

            public IRawGrammar GetGrammar(string scopeName)
            {
                if (_testGrammar != null && scopeName == "source.theme-test")
                {
                    using var testStream = new MemoryStream(Encoding.UTF8.GetBytes(_testGrammar));
                    using var testReader = new StreamReader(testStream);
                    return GrammarReader.ReadGrammarSync(testReader);
                }

                if (scopeName == "./dark_vs.json")
                    scopeName = "dark_vs.json";

                using var stream = ResourceReader.OpenStream(scopeName);
                using var reader = new StreamReader(stream);
                return GrammarReader.ReadGrammarSync(reader);
            }

            ICollection<string> IRegistryOptions.GetInjections(string scopeName)
            {
                return null;
            }

            IRawTheme IRegistryOptions.GetDefaultTheme()
            {
                using (Stream stream = ResourceReader.OpenStream("dark_plus.json"))
                using (StreamReader reader = new StreamReader(stream))
                {
                    return ThemeReader.ReadThemeSync(reader);
                }
            }
        }
    }
}
