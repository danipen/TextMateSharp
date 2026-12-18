using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;

namespace TextMateSharp.Grammars.Tests
{
    public class RegistryOptionsTests
    {
        [Test]
        public void Get_Available_Languages_Should_Return_Content()
        {
            RegistryOptions options = new RegistryOptions(ThemeName.Light);

            Assert.That(options.GetAvailableLanguages().Count, Is.EqualTo(64));
        }

        [Test]
        public void Get_Language_By_Extensions_Should_Return_Language()
        {
            RegistryOptions options = new RegistryOptions(ThemeName.Light);

            Assert.That(options.GetLanguageByExtension(".cs").Id, Is.EqualTo("csharp"));
        }

        [Test]
        public void Get_Scope_By_Extensions_Should_Return_Scope()
        {
            RegistryOptions options = new RegistryOptions(ThemeName.Light);

            Assert.That(options.GetScopeByExtension(".cs"), Is.EqualTo("source.cs"));
        }

        [TestCase(".c", "source.c")]
        [TestCase(".cpp", "source.cpp")]
        [TestCase(".h", "source.cpp")]
        [TestCase(".hpp", "source.cpp")]
        [TestCase(".js", "source.js")]
        [TestCase(".jsx", "source.js.jsx")]
        public void Get_Scope_By_Extensions_Should_Return_Scope_Of_The_Extension_Language(
            string extension, string expectedScope)
        {
            RegistryOptions options = new RegistryOptions(ThemeName.Light);

            Assert.That(options.GetScopeByExtension(extension), Is.EqualTo(expectedScope));
        }

        [Test]
        public void Get_Scope_By_Extensions_Should_Return_Null_For_Unknown_Extension()
        {
            RegistryOptions options = new RegistryOptions(ThemeName.Light);

            Assert.That(options.GetScopeByExtension(".unknown"), Is.Null);
        }

        [Test]
        public void Languages_Should_Have_File_Names_And_Patterns_From_Package_Json()
        {
            RegistryOptions options = new RegistryOptions(ThemeName.Light);

            Language dockerfile = options.GetLanguageByFileName("Dockerfile");

            Assert.That(dockerfile.Id, Is.EqualTo("dockerfile"));
            Assert.That(dockerfile.Filenames, Is.EqualTo(new[] { "Dockerfile", "Containerfile" }));
            Assert.That(dockerfile.FilenamePatterns, Is.EqualTo(new[] { "Dockerfile.*", "Containerfile.*" }));
            Assert.That(options.GetLanguageByExtension(".cs").Filenames, Is.Null);
            Assert.That(options.GetLanguageByExtension(".cs").FilenamePatterns, Is.Null);
        }

        // The expectations come from the packages' package.json files
        [TestCase("Makefile", "source.makefile")]
        [TestCase("makefile", "source.makefile")]
        [TestCase("GNUmakefile", "source.makefile")]
        [TestCase("Dockerfile", "source.dockerfile")]
        [TestCase("Containerfile", "source.dockerfile")]
        [TestCase("Jenkinsfile", "source.groovy")]
        [TestCase("Gemfile", "source.ruby")]
        [TestCase("PKGBUILD", "source.shell")]
        [TestCase(".env", "source.ini")]
        [TestCase("composer.lock", "source.json")]
        // typescript-basics claims tsconfig.json for jsonc, whose grammar is in the json package
        [TestCase("tsconfig.json", "source.json.comments")]
        public void Get_Scope_By_File_Name_Should_Return_Scope_Of_The_File_Name_Language(
            string fileName, string expectedScope)
        {
            RegistryOptions options = new RegistryOptions(ThemeName.Light);

            Assert.That(options.GetScopeByFileName(fileName), Is.EqualTo(expectedScope));
        }

        [TestCase("Dockerfile.dev", "source.dockerfile")]
        [TestCase("Jenkinsfile.release", "source.groovy")]
        [TestCase("tsconfig.app.json", "source.json.comments")]
        [TestCase("jsconfig-base.json", "source.json.comments")]
        [TestCase("docker-compose.yml", "source.yaml")]
        [TestCase("compose.yaml", "source.yaml")]
        public void Get_Scope_By_File_Name_Should_Match_File_Name_Patterns(string fileName, string expectedScope)
        {
            RegistryOptions options = new RegistryOptions(ThemeName.Light);

            Assert.That(options.GetScopeByFileName(fileName), Is.EqualTo(expectedScope));
        }

        [TestCase("/home/me/project/.git/config", "source.ini")]
        [TestCase(@"C:\project\.git\config", "source.ini")]
        [TestCase("/home/me/.config/git/config", "source.ini")]
        [TestCase(@"C:\project\Makefile", "source.makefile")]
        [TestCase("/home/me/project/Dockerfile.dev", "source.dockerfile")]
        [TestCase(@"C:\project\src\Program.cs", "source.cs")]
        public void Get_Scope_By_File_Name_Should_Accept_A_Path(string path, string expectedScope)
        {
            RegistryOptions options = new RegistryOptions(ThemeName.Light);

            Assert.That(options.GetScopeByFileName(path), Is.EqualTo(expectedScope));
        }

        [TestCase("Program.cs", "source.cs")]
        [TestCase("main.cpp", "source.cpp")]
        [TestCase("header.h", "source.cpp")]
        [TestCase("app.js", "source.js")]
        [TestCase("package.json", "source.json")]
        [TestCase("README.MD", "text.html.markdown")]
        public void Get_Scope_By_File_Name_Should_Fall_Back_To_The_Extension(string fileName, string expectedScope)
        {
            RegistryOptions options = new RegistryOptions(ThemeName.Light);

            Assert.That(options.GetScopeByFileName(fileName), Is.EqualTo(expectedScope));
            Assert.That(
                options.GetScopeByFileName(fileName),
                Is.EqualTo(options.GetScopeByExtension(Path.GetExtension(fileName))));
        }

        [TestCase("config")]
        [TestCase("Makefile.unknown")]
        [TestCase("file.unknown")]
        [TestCase("")]
        [TestCase(null)]
        public void Get_Scope_By_File_Name_Should_Return_Null_For_Unknown_File(string fileName)
        {
            RegistryOptions options = new RegistryOptions(ThemeName.Light);

            Assert.That(options.GetScopeByFileName(fileName), Is.Null);
            Assert.That(options.GetLanguageByFileName(fileName), Is.Null);
        }

        [TestCase("settings.foo", true)]
        [TestCase("settings.bar", true)]
        [TestCase("settings.baz", false)]
        [TestCase("build1.cfg", true)]
        [TestCase("build12.cfg", false)]
        [TestCase("/work/conf/app.cfg", true)]
        [TestCase("/work/deep/conf/app.cfg", true)]
        [TestCase("/work/conf/sub/app.cfg", false)]
        [TestCase("/work/src/a/b/special.txt", true)]
        [TestCase("/work/special.txt", false)]
        public void Get_Language_By_File_Name_Should_Match_Glob_Patterns_Of_A_Local_Package(
            string fileName, bool expectedMatch)
        {
            string directory = Path.Combine(Path.GetTempPath(), "textmatesharp-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            try
            {
                string packageJson = Path.Combine(directory, "package.json");
                File.WriteAllText(packageJson, @"{
                    ""name"": ""test"",
                    ""contributes"": {
                        ""languages"": [{
                            ""id"": ""test"",
                            ""filenamePatterns"": [ ""*.{foo,bar}"", ""build?.cfg"", ""**/conf/*.cfg"", ""**/src/**/special.txt"" ]
                        }],
                        ""grammars"": [{ ""language"": ""test"", ""scopeName"": ""source.test"", ""path"": ""./test.json"" }]
                    }
                }");

                RegistryOptions options = new RegistryOptions(ThemeName.Light);
                options.LoadFromLocalFile("TEST", packageJson);

                Language language = options.GetLanguageByFileName(fileName);

                Assert.That(language?.Id == "test", Is.EqualTo(expectedMatch));
                Assert.That(options.GetScopeByFileName(fileName) == "source.test", Is.EqualTo(expectedMatch));
            }
            finally
            {
                Directory.Delete(directory, true);
            }
        }

        [TestCase("NoGrammarFile")]
        [TestCase("NoGrammarFile.dev")]
        [TestCase("file.nogrammar")]
        public void Get_Scope_By_File_Name_Should_Return_Null_For_A_Language_Without_A_Grammar(string fileName)
        {
            string directory = Path.Combine(Path.GetTempPath(), "textmatesharp-" + Guid.NewGuid().ToString("N"));
            try
            {
                // A package may contribute languages and no grammars
                string packageJson = WritePackage(directory, "nogrammar", @"{
                    ""name"": ""nogrammar"",
                    ""contributes"": {
                        ""languages"": [{
                            ""id"": ""nogrammar"",
                            ""filenames"": [ ""NoGrammarFile"" ],
                            ""filenamePatterns"": [ ""NoGrammarFile.*"" ],
                            ""extensions"": [ "".nogrammar"" ]
                        }]
                    }
                }");

                RegistryOptions options = new RegistryOptions(ThemeName.Light);
                options.LoadFromLocalFile("NOGRAMMAR", packageJson);

                Assert.That(options.GetLanguageByFileName(fileName).Id, Is.EqualTo("nogrammar"));
                Assert.That(options.GetScopeByFileName(fileName), Is.Null);
                Assert.That(options.GetScopeByLanguageId("nogrammar"), Is.Null);
            }
            finally
            {
                Directory.Delete(directory, true);
            }
        }

        // A file name or a pattern of equal length in a package loaded later wins, as in VS Code;
        // an extension of equal length keeps the first, as GetScopeByExtension does
        [TestCase("Dockerfile", "local-docker", "source.local-docker")]
        [TestCase("Dockerfile.dev", "local-docker", "source.local-docker")]
        [TestCase("Buildfile", "second", "source.second")]
        [TestCase("Buildfile.release", "second", "source.second")]
        [TestCase("app.build", "first", "source.first")]
        [TestCase("Program.cs", "csharp", "source.cs")]
        public void Get_Scope_By_File_Name_Should_Prefer_File_Names_And_Patterns_Of_The_Package_Loaded_Last(
            string fileName, string expectedLanguage, string expectedScope)
        {
            string directory = Path.Combine(Path.GetTempPath(), "textmatesharp-" + Guid.NewGuid().ToString("N"));
            try
            {
                string localDocker = WritePackage(directory, "local-docker", @"{
                    ""name"": ""local-docker"",
                    ""contributes"": {
                        ""languages"": [{
                            ""id"": ""local-docker"",
                            ""filenames"": [ ""Dockerfile"" ],
                            ""filenamePatterns"": [ ""Dockerfile.*"" ],
                            ""extensions"": [ "".cs"" ]
                        }],
                        ""grammars"": [{ ""language"": ""local-docker"", ""scopeName"": ""source.local-docker"", ""path"": ""./docker.json"" }]
                    }
                }");
                string first = WritePackage(directory, "first", @"{
                    ""name"": ""first"",
                    ""contributes"": {
                        ""languages"": [{
                            ""id"": ""first"",
                            ""filenames"": [ ""Buildfile"" ],
                            ""filenamePatterns"": [ ""Buildfile.*"" ],
                            ""extensions"": [ "".build"" ]
                        }],
                        ""grammars"": [{ ""language"": ""first"", ""scopeName"": ""source.first"", ""path"": ""./first.json"" }]
                    }
                }");
                string second = WritePackage(directory, "second", @"{
                    ""name"": ""second"",
                    ""contributes"": {
                        ""languages"": [{
                            ""id"": ""second"",
                            ""filenames"": [ ""Buildfile"" ],
                            ""filenamePatterns"": [ ""Buildfile.*"" ],
                            ""extensions"": [ "".build"" ]
                        }],
                        ""grammars"": [{ ""language"": ""second"", ""scopeName"": ""source.second"", ""path"": ""./second.json"" }]
                    }
                }");

                RegistryOptions options = new RegistryOptions(ThemeName.Light);
                options.LoadFromLocalFile("LOCAL-DOCKER", localDocker);
                options.LoadFromLocalFile("FIRST", first);
                options.LoadFromLocalFile("SECOND", second);

                Assert.That(options.GetLanguageByFileName(fileName).Id, Is.EqualTo(expectedLanguage));
                Assert.That(options.GetScopeByFileName(fileName), Is.EqualTo(expectedScope));
            }
            finally
            {
                Directory.Delete(directory, true);
            }
        }

        static string WritePackage(string directory, string name, string packageJson)
        {
            string packageDirectory = Path.Combine(directory, name);
            Directory.CreateDirectory(packageDirectory);
            string path = Path.Combine(packageDirectory, "package.json");
            File.WriteAllText(path, packageJson);
            return path;
        }

        [Test]
        public void Get_Scope_By_Language_Id_Should_Return_Scope()
        {
            RegistryOptions options = new RegistryOptions(ThemeName.Light);

            Assert.That(options.GetScopeByLanguageId("csharp"), Is.EqualTo("source.cs"));
        }

        [Test]
        public void Load_Theme_Should_Return_Theme()
        {
            RegistryOptions options = new RegistryOptions(ThemeName.Light);

            foreach (ThemeName themeName in Enum.GetValues<ThemeName>())
                Assert.That(options.LoadTheme(themeName), Is.Not.Null, "Failed: " + themeName.ToString());
        }

        [Test]
        public void Get_Theme_By_Scrope_Name_Should_Return_Theme()
        {
            RegistryOptions options = new RegistryOptions(ThemeName.Light);

            Assert.That(options.GetTheme("./dark_vs.json"), Is.Not.Null);
        }

        [Test]
        public void Get_Grammar_By_Scope_Name_Should_Return_Grammar()
        {
            RegistryOptions options = new RegistryOptions(ThemeName.Light);

            foreach (var language in options.GetAvailableLanguages())
            {
                string scopeName = options.GetScopeByLanguageId(language.Id);
                Assert.That(options.GetGrammar(scopeName), Is.Not.Null, "Failed: " + language.Id);
            }
        }

        [Test]
        public void Get_Default_Theme_Should_Return_Current_Theme()
        {
            RegistryOptions options = new RegistryOptions(ThemeName.Light);

            Assert.IsTrue(options.GetDefaultTheme().GetName().Contains("Light"));
        }

        [Test]
        public void Assert_Every_Grammar_Parses_A_Line()
        {
            string sampleLine = "sample line";

            RegistryOptions options = new RegistryOptions(ThemeName.Light);

            Registry.Registry registry = new Registry.Registry(options);

            foreach (var language in options.GetAvailableLanguages())
            {
                try
                {
                    string scopeName = options.GetScopeByLanguageId(language.Id);
                    IGrammar grammar = registry.LoadGrammar(scopeName);
                    Assert.That(grammar.TokenizeLine(sampleLine), Is.Not.Null, "Failed: " + language.Id);
                }
                catch (Exception ex)
                {
                    Assert.Fail(
                        string.Format("[{0} grammar]: {1}", language.Id, ex.Message));
                }
            }
        }

        [Test]
        public void Assert_Every_Grammar_With_Language_Configuration_File_Has_Language_Configuration()
        {
            RegistryOptions options = new RegistryOptions(ThemeName.Light);

            foreach (var language in options.GetAvailableLanguages())
            {
                try
                {
                    if (!string.IsNullOrEmpty(language.ConfigurationFile))
                    {
                        if (language.Configuration == null)
                        {
                            Assert.Fail(string.Format("[{0} grammar]: Language configuration is null", language.Id));
                        }
                    }
                }
                catch (Exception ex)
                {
                    Assert.Fail(
                        string.Format("[{0} grammar]: {1}", language.Id, ex.Message));
                }
            }
        }

        [Test]
        public void Assert_Language_Configuration_Has_Surrounding_Pairs()
        {
            RegistryOptions options = new RegistryOptions(ThemeName.Light);

            var surroundingPairs = options.GetLanguageByExtension(".cs").Configuration.SurroundingPairs;
            Assert.IsNotEmpty(surroundingPairs);
            Assert.IsTrue(surroundingPairs.Any(pair => pair[0] == '(' && pair[1] == ')'));

            surroundingPairs = options.GetLanguageByExtension(".html").Configuration.SurroundingPairs;
            Assert.IsNotEmpty(surroundingPairs);
            Assert.IsTrue(surroundingPairs.Any(pair => pair[0] == '<' && pair[1] == '>'));
        }

        [Test]
        public void Assert_Every_Grammar_With_Snippets_Can_Load_Snippets()
        {
            RegistryOptions options = new RegistryOptions(ThemeName.Light);

            foreach (var grammarDefinition in options.GetAvailableGrammarDefinitions())
            {
                try
                {
                    if (grammarDefinition.Contributes == null || grammarDefinition.Contributes.Snippets == null)
                        continue;

                    Assert.That(grammarDefinition.LanguageSnippets, Is.Not.Null);
                }
                catch (Exception ex)
                {
                    Assert.Fail(
                        string.Format("[{0} grammar definition]: {1}", grammarDefinition.Name, ex.Message));
                }
            }
        }

        [Test]
        public void AssertLoadFromLocalDir()
        {
            RegistryOptions options = new RegistryOptions(ThemeName.Light);
            options.LoadFromLocalDir("GrammarAssets");
            Assert.NotNull(options.GetAvailableLanguages().First((language => language.Id == "qml")));
        }

        [Test]
        public void AssertLoadFromLocalFile()
        {
            RegistryOptions options = new RegistryOptions(ThemeName.Light);
            var combine = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "GrammarAssets", "qml", "package.json");
            options.LoadFromLocalFile("QML", combine);
            var language = options.GetAvailableLanguages().First((language => language.Id == "qml"));
            Assert.NotNull(language);
            string scopeName = options.GetScopeByLanguageId(language.Id);
            Assert.That(options.GetGrammar(scopeName), Is.Not.Null, "Failed: " + language.Id);
        }

        // The expectations come from the packages' package.json files (contributes.grammars[].injectTo)
        [Test]
        public void Get_Injections_Should_Return_The_Grammars_Injected_Into_Markdown()
        {
            RegistryOptions options = new RegistryOptions(ThemeName.Light);

            Assert.That(options.GetInjections("text.html.markdown"), Is.EquivalentTo(new[]
            {
                "markdown.math.block",
                "markdown.math.inline",
                "markdown.typst.codeblock"
            }));
        }

        [TestCase("source.ts", "documentation.injection.ts")]
        [TestCase("source.tsx", "documentation.injection.ts")]
        [TestCase("source.js", "documentation.injection.js.jsx")]
        [TestCase("source.js.jsx", "documentation.injection.js.jsx")]
        public void Get_Injections_Should_Return_The_Grammars_Injected_Into_A_Scope(
            string scopeName, string expectedInjection)
        {
            RegistryOptions options = new RegistryOptions(ThemeName.Light);

            // documentation.injection.js.jsx lists both source.js and source.js.jsx; it comes once
            Assert.That(options.GetInjections(scopeName), Is.EqualTo(new[] { expectedInjection }));
        }

        [TestCase("source.cs")]
        [TestCase("source")]
        [TestCase("text.html")]
        [TestCase("markdown.math.block")]
        [TestCase("")]
        [TestCase(null)]
        public void Get_Injections_Should_Return_Null_When_Nothing_Is_Injected(string scopeName)
        {
            RegistryOptions options = new RegistryOptions(ThemeName.Light);

            Assert.That(options.GetInjections(scopeName), Is.Null);
        }

        [Test]
        public void Markdown_Should_Be_Tokenized_With_Its_Injections()
        {
            RegistryOptions options = new RegistryOptions(ThemeName.Light);
            Registry.Registry registry = new Registry.Registry(options);
            IGrammar grammar = registry.LoadGrammar("text.html.markdown");

            List<string>[] scopes = TokenizeLines(grammar,
                "```typst",
                "#let x = 1",
                "```",
                "",
                "Some $x^2$ math");

            // markdown.typst.codeblock: the fenced code block is tokenized with the typst grammar
            Assert.That(scopes[1], Does.Contain("meta.embedded.block.typst"));
            Assert.That(scopes[1], Does.Contain("storage.type.typst"));
            // markdown.math.inline: inline math is tokenized with the markdown math grammar
            Assert.That(scopes[4], Does.Contain("markup.math.inline.markdown"));
            Assert.That(scopes[4], Does.Contain("constant.numeric.math.tex"));
        }

        [Test]
        public void Get_Injections_Should_Read_The_Injections_Of_A_Local_Package()
        {
            string directory = Path.Combine(Path.GetTempPath(), "textmatesharp-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            try
            {
                string packageJson = Path.Combine(directory, "package.json");
                File.WriteAllText(packageJson, @"{
                    ""name"": ""todo"",
                    ""contributes"": {
                        ""grammars"": [{
                            ""scopeName"": ""todo.injection"",
                            ""path"": ""./todo.json"",
                            ""injectTo"": [ ""source.cs"", ""text.html.markdown"" ]
                        }]
                    }
                }");
                File.WriteAllText(Path.Combine(directory, "todo.json"), @"{
                    ""scopeName"": ""todo.injection"",
                    ""injectionSelector"": ""L:comment"",
                    ""patterns"": [{ ""match"": ""TODO"", ""name"": ""keyword.todo"" }]
                }");

                RegistryOptions options = new RegistryOptions(ThemeName.Light);
                options.LoadFromLocalFile("TODO", packageJson);

                Assert.That(options.GetInjections("source.cs"), Is.EqualTo(new[] { "todo.injection" }));
                Assert.That(options.GetInjections("text.html.markdown"), Has.Member("todo.injection"));
                Assert.That(options.GetInjections("source.cpp"), Is.Null);

                Registry.Registry registry = new Registry.Registry(options);
                IGrammar grammar = registry.LoadGrammar("source.cs");
                List<string>[] scopes = TokenizeLines(grammar, "/* TODO: later */");

                Assert.That(scopes[0], Does.Contain("keyword.todo"));
            }
            finally
            {
                Directory.Delete(directory, true);
            }
        }

        [Test]
        public void Get_Injections_Should_Match_The_Prefixes_Of_A_Scope()
        {
            string directory = Path.Combine(Path.GetTempPath(), "textmatesharp-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            try
            {
                string packageJson = Path.Combine(directory, "package.json");
                File.WriteAllText(packageJson, @"{
                    ""name"": ""prefix"",
                    ""contributes"": {
                        ""grammars"": [
                            { ""scopeName"": ""inject.source"", ""path"": ""./a.json"", ""injectTo"": [ ""source"" ] },
                            { ""scopeName"": ""inject.cs"", ""path"": ""./b.json"", ""injectTo"": [ ""source.cs"" ] }
                        ]
                    }
                }");

                RegistryOptions options = new RegistryOptions(ThemeName.Light);
                options.LoadFromLocalFile("PREFIX", packageJson);

                // The shorter prefix first, as in VS Code
                Assert.That(options.GetInjections("source.cs"), Is.EqualTo(new[] { "inject.source", "inject.cs" }));
                Assert.That(options.GetInjections("source.css"), Is.EqualTo(new[] { "inject.source" }));
                Assert.That(options.GetInjections("source"), Is.EqualTo(new[] { "inject.source" }));
                Assert.That(options.GetInjections("text.html.markdown"), Is.EquivalentTo(new[]
                {
                    "markdown.math.block",
                    "markdown.math.inline",
                    "markdown.typst.codeblock"
                }));
            }
            finally
            {
                Directory.Delete(directory, true);
            }
        }

        private static List<string>[] TokenizeLines(IGrammar grammar, params string[] lines)
        {
            List<string>[] scopes = new List<string>[lines.Length];
            IStateStack state = null;
            for (int i = 0; i < lines.Length; i++)
            {
                ITokenizeLineResult result = grammar.TokenizeLine(lines[i], state, TimeSpan.MaxValue);
                scopes[i] = result.Tokens.SelectMany(token => token.Scopes).Distinct().ToList();
                state = result.RuleStack;
            }

            return scopes;
        }
    }
}