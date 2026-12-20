using System;
using System.Linq;

using NUnit.Framework;

namespace TextMateSharp.Grammars.Tests
{
    // Rules of these grammars have a repository of their own, and include rules of the outer one.
    [TestFixture]
    public class NestedRepositoryTests
    {
        [TestCase("swift", "var teamScore = 0", "var", "keyword.other.declaration-specifier.swift")]
        [TestCase("swift", "var teamScore = 0", "0", "constant.numeric.integer.decimal.swift")]
        [TestCase("objective-c", "- (BOOL)isAdult { return self.age >= 18; }", "return", "keyword.control.objc")]
        [TestCase("objective-cpp", "- (BOOL)isAdult { return self.age >= 18; }", "return", "keyword.control.objcpp")]
        public void Tokenizes_Rules_Of_The_Outer_Repository(string languageId, string line, string text, string scope)
        {
            var options = new RegistryOptions(ThemeName.DarkPlus);
            IGrammar grammar = new Registry.Registry(options).LoadGrammar(options.GetScopeByLanguageId(languageId));

            int start = line.IndexOf(text, StringComparison.Ordinal);
            IToken token = grammar.TokenizeLine(line).Tokens.Single(t => t.StartIndex <= start && start < t.EndIndex);

            Assert.That(line.Substring(token.StartIndex, token.EndIndex - token.StartIndex), Is.EqualTo(text));
            Assert.That(token.Scopes, Does.Contain(scope));
        }
    }
}
