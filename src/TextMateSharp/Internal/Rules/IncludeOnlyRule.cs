using System.Collections.Generic;

namespace TextMateSharp.Internal.Rules
{
    internal sealed class IncludeOnlyRule : Rule
    {
        internal bool HasMissingPatterns { get; private set; }
        internal IList<RuleId> Patterns { get; private set; }

        private RegExpSourceList _cachedCompiledPatterns;

        internal IncludeOnlyRule(RuleId id, string name, string contentName, CompilePatternsResult patterns) : base(id, name, contentName)
        {
            Patterns = patterns.Patterns;
            HasMissingPatterns = patterns.HasMissingPatterns;

            _cachedCompiledPatterns = null;
        }

        public override void CollectPatternsRecursive(IRuleRegistry grammar, RegExpSourceList sourceList, bool isFirst)
        {
            foreach (var pattern in this.Patterns)
            {
                Rule rule = grammar.GetRule(pattern);
                rule.CollectPatternsRecursive(grammar, sourceList, false);
            }
        }

        public override CompiledRule Compile(IRuleRegistry grammar, string endRegexSource, bool allowA, bool allowG)
        {
            if (this._cachedCompiledPatterns == null)
            {
                this._cachedCompiledPatterns = new RegExpSourceList(grammar);
                this.CollectPatternsRecursive(grammar, this._cachedCompiledPatterns, true);
            }
            return this._cachedCompiledPatterns.Compile(allowA, allowG);
        }
    }
}