using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml;

using NUnit.Framework;

using TextMateSharp.Grammars;
using TextMateSharp.Internal.Grammars.Reader;
using TextMateSharp.Internal.Types;
using TextMateSharp.Registry;
using TextMateSharp.Themes;

namespace TextMateSharp.Tests.Internal.Grammars.Reader
{
    class PListGrammarReaderTests
    {
        // erlang-ls/grammar's Erlang.plist, as VS Code's Erlang extension ships it; see Resources/erlang/README.md
        static readonly string ErlangPath = Path.Combine(
            TestContext.CurrentContext.TestDirectory, "Resources", "erlang", "Erlang.plist");

        [Test]
        public void Read_Erlang_Plist_Grammar()
        {
            IRawGrammar grammar;
            using (StreamReader reader = new StreamReader(ErlangPath))
            {
                grammar = GrammarReader.ReadGrammarSync(reader);
            }

            Assert.AreEqual("Erlang", grammar.GetName());
            Assert.AreEqual("source.erlang", grammar.GetScopeName());
            CollectionAssert.AreEqual(
                new[] { "erl", "escript", "hrl", "xrl", "yrl" },
                grammar.GetFileTypes());
            Assert.IsNotNull(grammar.GetRepository().GetProp("module-directive"));
            Assert.AreEqual(1, grammar.GetInjections().Count);
            Assert.IsTrue(grammar.GetInjections().ContainsKey("L:source.erlang meta.type.erlang - comment - string"));
        }

        [Test]
        public void Tokenize_With_Erlang_Plist_Grammar()
        {
            IGrammar grammar = new Registry.Registry(new RegistryOptions(ThemeName.DarkPlus)).LoadGrammarFromPathSync(
                ErlangPath, 0, new Dictionary<string, int>());

            string[] lines =
            {
                "-module(hello).",
                "greet(Name) -> io:format(\"Hello ~s~n\", [Name]).",
                "X = <<1, 2>>.",
            };

            List<string> tokens = new List<string>();
            IStateStack state = null;
            foreach (string line in lines)
            {
                ITokenizeLineResult result = grammar.TokenizeLine(line, state, TimeSpan.MaxValue);
                state = result.RuleStack;
                foreach (IToken token in result.Tokens)
                {
                    int start = Math.Min(token.StartIndex, line.Length);
                    int end = Math.Min(token.EndIndex, line.Length);
                    tokens.Add(line.Substring(start, end - start) + " " + token.Scopes[token.Scopes.Count - 1]);
                }
            }

            Assert.That(tokens, Does.Contain("module keyword.control.directive.module.erlang"));
            Assert.That(tokens, Does.Contain("hello entity.name.type.class.module.definition.erlang"));
            Assert.That(tokens, Does.Contain("greet entity.name.function.definition.erlang"));
            Assert.That(tokens, Does.Contain("Name variable.other.erlang"));
            Assert.That(tokens, Does.Contain("io entity.name.type.class.module.erlang"));
            Assert.That(tokens, Does.Contain("~ punctuation.definition.placeholder.erlang"));
            // the grammar writes this begin pattern with &lt;&lt;
            Assert.That(tokens, Does.Contain("<< punctuation.definition.binary.begin.erlang"));
        }

        [Test]
        public void Plist_And_Json_Grammars_Should_Tokenize_The_Same()
        {
            string plist = @"<?xml version=""1.0"" encoding=""UTF-8""?>
<!DOCTYPE plist PUBLIC ""-//Apple//DTD PLIST 1.0//EN"" ""http://www.apple.com/DTDs/PropertyList-1.0.dtd"">
<plist version=""1.0"">
<dict>
    <key>scopeName</key>
    <string>source.test</string>
    <key>patterns</key>
    <array>
        <dict>
            <key>include</key>
            <string>#comment</string>
        </dict>
        <dict>
            <key>match</key>
            <string>\b(if|else)\b</string>
            <key>name</key>
            <string>keyword.control.test</string>
        </dict>
        <dict>
            <key>begin</key>
            <string>""</string>
            <key>end</key>
            <string>""</string>
            <key>name</key>
            <string>string.quoted.double.test</string>
            <key>patterns</key>
            <array>
                <dict>
                    <key>match</key>
                    <string>\\.</string>
                    <key>name</key>
                    <string>constant.character.escape.test</string>
                </dict>
            </array>
        </dict>
    </array>
    <key>repository</key>
    <dict>
        <key>comment</key>
        <dict>
            <key>match</key>
            <string>//.*$</string>
            <key>name</key>
            <string>comment.line.test</string>
        </dict>
    </dict>
</dict>
</plist>";

            string json = @"{
    ""scopeName"": ""source.test"",
    ""patterns"": [
        { ""include"": ""#comment"" },
        { ""match"": ""\\b(if|else)\\b"", ""name"": ""keyword.control.test"" },
        {
            ""begin"": ""\"""", ""end"": ""\"""", ""name"": ""string.quoted.double.test"",
            ""patterns"": [ { ""match"": ""\\\\."", ""name"": ""constant.character.escape.test"" } ]
        }
    ],
    ""repository"": {
        ""comment"": { ""match"": ""//.*$"", ""name"": ""comment.line.test"" }
    }
}";

            const string line = "if \"a\\\"b\" else // done";

            string fromPlist = Tokenize(Read(plist), line);
            string fromJson = Tokenize(Read(json), line);

            Assert.AreEqual(fromJson, fromPlist);
            StringAssert.Contains("\\\" source.test string.quoted.double.test constant.character.escape.test", fromPlist);
            StringAssert.Contains("// done source.test comment.line.test", fromPlist);
        }

        [Test]
        public void Read_Every_Plist_Value_Type()
        {
            IRawGrammar grammar = Read(@"<?xml version=""1.0"" encoding=""UTF-8""?>
<plist version=""1.0"">
<dict>
    <!-- a comment -->
    <key>scopeName</key>
    <string>source.test</string>
    <key>name</key>
    <string>  spaces kept  </string>
    <key>firstLineMatch</key>
    <string><![CDATA[^#!.*<test>]]></string>
    <key>fileTypes</key>
    <array>
        <string>a&amp;b</string>
        <string/>
    </array>
    <key>repository</key>
    <dict>
        <key>block</key>
        <dict>
            <key>begin</key>
            <string>&lt;</string>
            <key>end</key>
            <string>&gt;</string>
            <key>applyEndPatternLast</key>
            <integer>1</integer>
            <key>patterns</key>
            <array/>
        </dict>
        <key>other</key>
        <dict>
            <key>begin</key>
            <string>a</string>
            <key>end</key>
            <string>b</string>
            <key>applyEndPatternLast</key>
            <true/>
        </dict>
        <key>empty</key>
        <dict/>
    </dict>
    <key>patterns</key>
    <array/>
</dict>
</plist>");

            Assert.AreEqual("source.test", grammar.GetScopeName());
            Assert.AreEqual("  spaces kept  ", grammar.GetName());
            Assert.AreEqual("^#!.*<test>", grammar.GetFirstLineMatch());
            CollectionAssert.AreEqual(new[] { "a&b", "" }, grammar.GetFileTypes());
            Assert.AreEqual(0, grammar.GetPatterns().Count);

            IRawRule block = grammar.GetRepository().GetProp("block");
            Assert.AreEqual("<", block.GetBegin());
            Assert.AreEqual(">", block.GetEnd());
            Assert.IsTrue(block.IsApplyEndPatternLast());
            Assert.AreEqual(0, block.GetPatterns().Count);

            Assert.IsTrue(grammar.GetRepository().GetProp("other").IsApplyEndPatternLast());
            Assert.IsNotNull(grammar.GetRepository().GetProp("empty"));
        }

        [Test]
        public void Read_Plist_With_Leading_Whitespace_And_No_Xml_Declaration()
        {
            IRawGrammar grammar = Read("\r\n  <plist version=\"1.0\"><dict><key>scopeName</key><string>source.test</string></dict></plist>");

            Assert.AreEqual("source.test", grammar.GetScopeName());
        }

        [Test]
        public void Read_Plist_Should_Not_Load_Its_Dtd()
        {
            // An unreachable DTD: reading fails if it is loaded
            IRawGrammar grammar = Read(@"<?xml version=""1.0"" encoding=""UTF-8""?>
<!DOCTYPE plist SYSTEM ""http://unreachable.invalid/PropertyList-1.0.dtd"">
<plist version=""1.0""><dict><key>scopeName</key><string>source.test</string></dict></plist>");

            Assert.AreEqual("source.test", grammar.GetScopeName());
        }

        [Test]
        public void Read_Malformed_Plist_Should_Throw()
        {
            Assert.Throws<XmlException>(() => Read(
                "<plist version=\"1.0\"><dict><key>scopeName</key><string>source.test</dict></plist>"));
        }

        [TestCase("<plist version=\"1.0\"/>")]
        [TestCase("<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n<plist version=\"1.0\">\n</plist>")]
        [TestCase("")]
        [TestCase("  \r\n")]
        public void Read_Empty_Grammar_Should_Throw(string contents)
        {
            Assert.Throws<InvalidDataException>(() => Read(contents));
        }

        [TestCase("<plist version=\"1.0\"><array><dict/></array></plist>", "array")]
        [TestCase("<plist version=\"1.0\"><string>source.test</string></plist>", "string")]
        [TestCase("<plist version=\"1.0\"><true/></plist>", "true")]
        [TestCase("[ { \"scopeName\": \"source.test\" } ]", "array")]
        public void Read_Grammar_Without_A_Dictionary_Root_Should_Throw(string contents, string root)
        {
            InvalidDataException e = Assert.Throws<InvalidDataException>(() => Read(contents));

            StringAssert.Contains("<" + root + ">", e.Message);
        }

        [Test]
        [SetCulture("de-DE")]
        public void Read_Plist_Numbers_With_A_Decimal_Comma_Culture()
        {
            IRawGrammar grammar = Read("<plist version=\"1.0\"><dict><key>scopeName</key><string>source.test</string>"
                + "<key>real</key><real>1.5</real><key>integer</key><integer>1000</integer></dict></plist>");

            IDictionary<string, object> raw = (IDictionary<string, object>)grammar;
            Assert.AreEqual(1.5f, raw["real"]);
            Assert.AreEqual(1000, raw["integer"]);
        }

        [TestCase("<dict><key>scopeName</key><string>source.test</string><string>other</string></dict>")]
        [TestCase("<dict><key>scopeName</key><string>source.test</string><dict/></dict>")]
        [TestCase("<dict><key>scopeName</key><string>source.test</string><array/></dict>")]
        [TestCase("<dict><string>source.test</string></dict>")]
        public void Read_Plist_Value_Without_A_Key_Should_Throw(string dict)
        {
            InvalidDataException e = Assert.Throws<InvalidDataException>(
                () => Read("<plist version=\"1.0\">" + dict + "</plist>"));

            StringAssert.Contains("<key>", e.Message);
        }

        [Test]
        public void Read_Plist_With_Two_Root_Values_Should_Throw()
        {
            Assert.Throws<InvalidDataException>(() => Read("<plist version=\"1.0\">"
                + "<dict><key>scopeName</key><string>source.first</string></dict>"
                + "<dict><key>scopeName</key><string>source.second</string></dict></plist>"));
        }

        [Test]
        public void Load_Empty_Plist_Grammar_From_Path_Should_Throw()
        {
            string path = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName() + ".plist");
            File.WriteAllText(path, "<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n<plist version=\"1.0\"/>\n");
            try
            {
                Registry.Registry registry = new Registry.Registry(new RegistryOptions(ThemeName.DarkPlus));

                Assert.Throws<InvalidDataException>(
                    () => registry.LoadGrammarFromPathSync(path, 0, new Dictionary<string, int>()));
            }
            finally
            {
                File.Delete(path);
            }
        }

        const string Latin1Plist = @"<?xml version=""1.0"" encoding=""ISO-8859-1""?>
<plist version=""1.0"">
<dict>
    <key>scopeName</key>
    <string>source.latin</string>
    <key>name</key>
    <string>Café</string>
    <key>patterns</key>
    <array>
        <dict>
            <key>match</key>
            <string>é+</string>
            <key>name</key>
            <string>keyword.accent.latin</string>
        </dict>
    </array>
</dict>
</plist>";

        [Test]
        public void Load_Plist_Grammar_From_Path_Should_Honor_Its_Encoding_Declaration()
        {
            string path = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName() + ".plist");
            File.WriteAllBytes(path, Encoding.Latin1.GetBytes(Latin1Plist));
            try
            {
                IGrammar grammar = new Registry.Registry(new RegistryOptions(ThemeName.DarkPlus))
                    .LoadGrammarFromPathSync(path, 0, new Dictionary<string, int>());

                Assert.AreEqual("Café", grammar.GetName());
                const string line = "caféé";
                IToken last = grammar.TokenizeLine(line).Tokens.Last(token => token.StartIndex < line.Length);
                Assert.AreEqual(3, last.StartIndex);
                Assert.AreEqual("keyword.accent.latin", last.Scopes[last.Scopes.Count - 1]);
            }
            finally
            {
                File.Delete(path);
            }
        }

        [Test]
        public void Read_Plist_Stream_Should_Honor_Its_Encoding_Declaration()
        {
            IRawGrammar grammar = ReadBytes(Encoding.Latin1.GetBytes("\r\n " + Latin1Plist));

            Assert.AreEqual("Café", grammar.GetName());
            Assert.AreEqual("é+", grammar.GetPatterns().Single().GetMatch());
        }

        [Test]
        public void Read_Plist_Stream_With_Byte_Order_Mark_And_Leading_Whitespace()
        {
            string plist = "\n  <plist version=\"1.0\"><dict><key>scopeName</key><string>source.test</string>"
                + "<key>name</key><string>Café</string></dict></plist>";

            IRawGrammar utf8 = ReadBytes(new UTF8Encoding(true).GetPreamble().Concat(Encoding.UTF8.GetBytes(plist)).ToArray());
            IRawGrammar utf16 = ReadBytes(Encoding.Unicode.GetPreamble().Concat(Encoding.Unicode.GetBytes(plist)).ToArray());

            Assert.AreEqual("Café", utf8.GetName());
            Assert.AreEqual("Café", utf16.GetName());
        }

        [Test]
        public void Read_Json_Stream()
        {
            IRawGrammar grammar = ReadBytes(Encoding.UTF8.GetBytes("{ \"scopeName\": \"source.test\", \"name\": \"Café\" }"));

            Assert.AreEqual("source.test", grammar.GetScopeName());
            Assert.AreEqual("Café", grammar.GetName());
        }

        [TestCase("<plist version=\"1.0\"><dict><key>scopeName</key><string>source.test</string></dict></plist>")]
        [TestCase("{ \"scopeName\": \"source.test\" }")]
        public void Read_Stream_From_Its_Position_And_Leave_It_Open(string contents)
        {
            byte[] bytes = Encoding.UTF8.GetBytes("skipped " + contents);
            using (MemoryStream stream = new MemoryStream(bytes))
            {
                stream.Position = "skipped ".Length;

                Assert.AreEqual("source.test", GrammarReader.ReadGrammarSync(stream).GetScopeName());
                Assert.IsTrue(stream.CanRead);
            }
        }

        [TestCase("\n <plist version=\"1.0\"><dict><key>scopeName</key><string>source.test</string></dict></plist>")]
        [TestCase("\n { \"scopeName\": \"source.test\" }")]
        public void Read_Stream_That_Cannot_Seek(string contents)
        {
            using (NonSeekableStream stream = new NonSeekableStream(Encoding.UTF8.GetBytes(contents)))
            {
                Assert.AreEqual("source.test", GrammarReader.ReadGrammarSync(stream).GetScopeName());
            }
        }

        class NonSeekableStream : MemoryStream
        {
            public NonSeekableStream(byte[] contents) : base(contents)
            {
            }

            public override bool CanSeek => false;

            public override long Position
            {
                get => throw new NotSupportedException();
                set => throw new NotSupportedException();
            }

            public override long Seek(long offset, SeekOrigin loc) => throw new NotSupportedException();
        }

        static IRawGrammar ReadBytes(byte[] contents)
        {
            using (MemoryStream stream = new MemoryStream(contents))
            {
                return GrammarReader.ReadGrammarSync(stream);
            }
        }

        static IRawGrammar Read(string contents)
        {
            using (MemoryStream stream = new MemoryStream(Encoding.UTF8.GetBytes(contents)))
            using (StreamReader reader = new StreamReader(stream))
            {
                return GrammarReader.ReadGrammarSync(reader);
            }
        }

        static string Tokenize(IRawGrammar rawGrammar, string line)
        {
            IGrammar grammar = new Registry.Registry(new SingleGrammarRegistry(rawGrammar))
                .LoadGrammar(rawGrammar.GetScopeName());
            ITokenizeLineResult result = grammar.TokenizeLine(line);

            return string.Join("\n", result.Tokens.Select(token =>
            {
                int start = Math.Min(token.StartIndex, line.Length);
                int end = Math.Min(token.EndIndex, line.Length);
                return line.Substring(start, end - start) + " " + string.Join(" ", token.Scopes);
            }));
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
    }
}
