using Moq;
using NUnit.Framework;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Text;
using TextMateSharp.Internal.Themes.Reader;
using TextMateSharp.Registry;
using TextMateSharp.Themes;

namespace TextMateSharp.Tests.Themes
{
    [TestFixture]
    public class MalformedThemeTests
    {
        // JSON values of every type but string, as they come out of ThemeReader:
        // int, double, bool, an object (ThemeRaw) and an array (List<object>)
        private static readonly string[] NonStringValues =
        {
            "1",
            "2.5",
            "true",
            @"{ ""a"": ""b"" }",
            @"[ ""c"" ]"
        };

        // JSON values of every type but object
        private static readonly string[] NonObjectValues =
        {
            @"""text""",
            "1",
            "2.5",
            "true",
            @"[ ""c"" ]"
        };

        [TestCaseSource(nameof(NonStringValues))]
        public void CreateFromRawTheme_ScopeArrayWithNonStringEntry_SkipsTheEntry(string value)
        {
            // Arrange
            string json = @"{
                ""tokenColors"": [
                    { ""scope"": [ ""string"", " + value + @", ""keyword"" ], ""settings"": { ""foreground"": ""#FF0000"" } }
                ]
            }";

            // Act
            Theme theme = CreateTheme(json);

            // Assert
            Assert.AreEqual(new[] { "#FF0000" }, MatchForegrounds(theme, "string"));
            Assert.AreEqual(new[] { "#FF0000" }, MatchForegrounds(theme, "keyword"));
        }

        [TestCaseSource(nameof(NonStringValues))]
        public void CreateFromRawTheme_ColorsWithNonStringValue_SkipsTheValue(string value)
        {
            // Arrange
            string json = @"{
                ""colors"": {
                    ""editor.foreground"": ""#111111"",
                    ""editor.lineHeight"": " + value + @",
                    ""editor.background"": ""#222222""
                }
            }";

            // Act
            Theme theme = CreateTheme(json);
            ReadOnlyDictionary<string, string> colors = theme.GetGuiColorDictionary();

            // Assert
            Assert.AreEqual(2, colors.Count);
            Assert.AreEqual("#111111", colors["editor.foreground"]);
            Assert.AreEqual("#222222", colors["editor.background"]);
        }

        [TestCaseSource(nameof(NonObjectValues))]
        public void CreateFromRawTheme_ColorsNotAnObject_HasNoColors(string value)
        {
            // Arrange
            string json = @"{
                ""colors"": " + value + @",
                ""tokenColors"": [
                    { ""scope"": ""keyword"", ""settings"": { ""foreground"": ""#FF0000"" } }
                ]
            }";

            // Act
            Theme theme = CreateTheme(json);

            // Assert
            Assert.AreEqual(0, theme.GetGuiColorDictionary().Count);
            Assert.AreEqual(new[] { "#FF0000" }, MatchForegrounds(theme, "keyword"));
        }

        [TestCaseSource(nameof(NonStringValues))]
        public void CreateFromRawTheme_NonStringForegroundOrBackground_IsIgnored(string value)
        {
            // Arrange
            string json = @"{
                ""tokenColors"": [
                    { ""scope"": ""keyword"", ""settings"": { ""foreground"": " + value + @", ""fontStyle"": ""bold"" } },
                    { ""scope"": ""string"", ""settings"": { ""background"": " + value + @", ""fontStyle"": ""italic"" } }
                ]
            }";

            // Act
            Theme theme = CreateTheme(json);
            List<ThemeTrieElementRule> keyword = theme.Match(new List<string> { "keyword" });
            List<ThemeTrieElementRule> str = theme.Match(new List<string> { "string" });

            // Assert
            Assert.AreEqual(1, keyword.Count);
            Assert.AreEqual(FontStyle.Bold, keyword[0].fontStyle);
            Assert.AreEqual(0, keyword[0].foreground);
            Assert.AreEqual(1, str.Count);
            Assert.AreEqual(FontStyle.Italic, str[0].fontStyle);
            Assert.AreEqual(0, str[0].background);
        }

        [TestCaseSource(nameof(NonStringValues))]
        public void CreateFromRawTheme_NonStringNameOrInclude_IsIgnored(string value)
        {
            // Arrange
            string json = @"{
                ""name"": " + value + @",
                ""include"": " + value + @",
                ""tokenColors"": [
                    { ""name"": " + value + @", ""scope"": ""keyword"", ""settings"": { ""foreground"": ""#FF0000"" } }
                ]
            }";

            // Act
            Theme theme = CreateTheme(json);

            // Assert
            Assert.AreEqual(new[] { "#FF0000" }, MatchForegrounds(theme, "keyword"));
        }

        [TestCaseSource(nameof(NonObjectValues))]
        public void CreateFromRawTheme_RuleSettingsNotAnObject_SkipsTheRule(string value)
        {
            // Arrange
            string json = @"{
                ""tokenColors"": [
                    { ""scope"": ""string"", ""settings"": " + value + @" },
                    { ""scope"": ""keyword"", ""settings"": { ""foreground"": ""#FF0000"" } }
                ]
            }";

            // Act
            Theme theme = CreateTheme(json);

            // Assert
            Assert.AreEqual(new string[0], MatchForegrounds(theme, "string"));
            Assert.AreEqual(new[] { "#FF0000" }, MatchForegrounds(theme, "keyword"));
        }

        [TestCaseSource(nameof(NonObjectValues))]
        public void CreateFromRawTheme_TokenColorsWithNonObjectEntry_SkipsTheEntry(string value)
        {
            // Arrange
            string json = @"{
                ""tokenColors"": [
                    " + value + @",
                    { ""scope"": ""keyword"", ""settings"": { ""foreground"": ""#FF0000"" } }
                ]
            }";

            // Act
            Theme theme = CreateTheme(json);

            // Assert
            Assert.AreEqual(new[] { "#FF0000" }, MatchForegrounds(theme, "keyword"));
        }

        [TestCase(@"""./theme.tmTheme""")]
        [TestCase("1")]
        [TestCase("true")]
        [TestCase(@"{ ""scope"": ""keyword"" }")]
        public void CreateFromRawTheme_TokenColorsNotAnArray_HasNoRules(string value)
        {
            // Arrange
            string json = @"{
                ""colors"": { ""editor.foreground"": ""#111111"" },
                ""tokenColors"": " + value + @"
            }";

            // Act
            Theme theme = CreateTheme(json);

            // Assert
            Assert.AreEqual(new string[0], MatchForegrounds(theme, "keyword"));
            Assert.AreEqual("#111111", theme.GetGuiColorDictionary()["editor.foreground"]);
        }

        private static Theme CreateTheme(string json)
        {
            IRawTheme rawTheme;
            using (StreamReader reader = new StreamReader(new MemoryStream(Encoding.UTF8.GetBytes(json))))
            {
                rawTheme = ThemeReader.ReadThemeSync(reader);
            }

            Mock<IRegistryOptions> mockRegistryOptions = new Mock<IRegistryOptions>();
            return Theme.CreateFromRawTheme(rawTheme, mockRegistryOptions.Object);
        }

        private static string[] MatchForegrounds(Theme theme, string scope)
        {
            List<ThemeTrieElementRule> rules = theme.Match(new List<string> { scope });

            string[] result = new string[rules.Count];
            for (int i = 0; i < rules.Count; i++)
            {
                result[i] = theme.GetColor(rules[i].foreground);
            }

            return result;
        }
    }
}
