using System.Linq;

using NUnit.Framework;

namespace TextMateSharp.Grammars.Tests
{
    // The lower case of "I" is "ı" in Turkish, and the upper case of "i" is "İ".
    [TestFixture]
    [SetCulture("tr-TR")]
    public class CultureTests
    {
        [TestCase(".ini", "key=value", "keyword.other.definition.ini")]
        [TestCase(".css", "@IMPORT url(a.css);", "keyword.control.at-rule.import.css")]
        [TestCase(".php", "FINAL CLASS A {}", "storage.modifier.final.php")]
        public void Tokenizes_With_The_Scopes_Of_The_Grammar(string extension, string line, string scope)
        {
            var options = new RegistryOptions(ThemeName.DarkPlus);
            IGrammar grammar = new Registry.Registry(options).LoadGrammar(options.GetScopeByExtension(extension));

            Assert.That(grammar.TokenizeLine(line).Tokens.SelectMany(token => token.Scopes), Does.Contain(scope));
        }
    }
}
