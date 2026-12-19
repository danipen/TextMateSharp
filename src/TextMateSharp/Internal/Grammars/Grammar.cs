using TextMateSharp.Internal.Oniguruma;
using System;
using System.Collections.Generic;

using TextMateSharp.Grammars;
using TextMateSharp.Internal.Grammars.Parser;
using TextMateSharp.Internal.Matcher;
using TextMateSharp.Internal.Rules;
using TextMateSharp.Internal.Types;
using TextMateSharp.Themes;

namespace TextMateSharp.Internal.Grammars
{
    public sealed class Grammar : IGrammar, IRuleFactoryHelper
    {
        private readonly string _rootScopeName;
        private RuleId _rootId;
        private int _lastRuleId;
        private volatile bool _isCompiling;
        private readonly object _tokenizeLock = new object();
        private readonly Dictionary<RuleId, Rule> _ruleId2desc;
        private readonly Dictionary<string, IRawGrammar> _includedGrammars;
        private readonly IGrammarRepository _grammarRepository;
        private readonly IRawGrammar _rawGrammar;
        private List<Injection> _injections;
        private readonly BasicScopeAttributesProvider _basicScopeAttributesProvider;
        private readonly List<TokenTypeMatcher> _tokenTypeMatchers;
        private readonly BalancedBracketSelectors _balancedBracketSelectors;

        // The regex patterns this grammar's scanners have parsed, shared by its rules.
        internal OnigPatternCache PatternCache { get; } = new OnigPatternCache();

        public Grammar(
            string scopeName,
            IRawGrammar grammar,
            int initialLanguage,
            Dictionary<string, int> embeddedLanguages,
            Dictionary<string, int> tokenTypes,
            BalancedBracketSelectors balancedBracketSelectors,
            IGrammarRepository grammarRepository,
            IThemeProvider themeProvider)
        {
            _rootScopeName = scopeName;
            _basicScopeAttributesProvider = new BasicScopeAttributesProvider(initialLanguage, themeProvider, embeddedLanguages);
            _balancedBracketSelectors = balancedBracketSelectors;
            _rootId = null;
            _lastRuleId = 0;
            _includedGrammars = new Dictionary<string, IRawGrammar>();
            _grammarRepository = grammarRepository;
            _rawGrammar = InitGrammar(grammar, null);
            _ruleId2desc = new Dictionary<RuleId, Rule>();
            _injections = null;
            _tokenTypeMatchers = GenerateTokenTypeMatchers(tokenTypes);
        }

        public void OnDidChangeTheme()
        {
            this._basicScopeAttributesProvider.OnDidChangeTheme();
        }

        internal BasicScopeAttributes GetMetadataForScope(string scope)
        {
            return this._basicScopeAttributesProvider.GetBasicScopeAttributes(scope);
        }

        public bool IsCompiling => _isCompiling;

        internal List<Injection> GetInjections()
        {
            if (this._injections == null)
            {
                this._injections = new List<Injection>();

                var grammarRepository = new GrammarRepository(this);
                var scopeName = this._rootScopeName;
                var grammar = grammarRepository.Lookup(scopeName);

                if (grammar != null)
                {
                    // add injections from the current grammar
                    Dictionary<string, IRawRule> rawInjections = grammar.GetInjections();
                    if (rawInjections != null)
                    {
                        foreach (string expression in rawInjections.Keys)
                        {
                            IRawRule rule = rawInjections[expression];
                            CollectInjections(this._injections, expression, rule, this, grammar);
                        }
                    }
                }

                // add injection grammars contributed for the current scope
                var injectionScopeNames = this._grammarRepository.Injections(scopeName);

                if (injectionScopeNames != null)
                {
                    foreach (string injectionScopeName in injectionScopeNames)
                    {
                        IRawGrammar injectionGrammar = this.GetExternalGrammar(injectionScopeName);
                        if (injectionGrammar != null)
                        {
                            string selector = injectionGrammar.GetInjectionSelector();
                            if (selector != null)
                            {
                                CollectInjections(
                                    this._injections,
                                    selector,
                                    (IRawRule)injectionGrammar,
                                    this,
                                    injectionGrammar);
                            }
                        }
                    }
                }

                // sort by priority
                _injections.Sort((i1, i2) =>
                {
                    return i1.Priority - i2.Priority;
                });
            }

            return this._injections;
        }

        private static void CollectInjections(List<Injection> result, string selector, IRawRule rule,
                IRuleFactoryHelper ruleFactoryHelper, IRawGrammar grammar)
        {
            var matchers = Matcher.Matcher.CreateMatchers(selector);
            RuleId ruleId = RuleFactory.GetCompiledRuleId(rule, ruleFactoryHelper, grammar.GetRepository());

            foreach (MatcherWithPriority<List<string>> matcher in matchers)
            {
                result.Add(new Injection(
                    matcher.Matcher,
                    ruleId,
                    grammar,
                    matcher.Priority));
            }
        }

        public Rule RegisterRule(Func<RuleId, Rule> factory)
        {
            RuleId id = RuleId.Of(++this._lastRuleId);
            Rule result = factory(id);
            this._ruleId2desc[id] = result;
            return result;
        }

        public Rule GetRule(RuleId patternId)
        {
            Rule result;
            this._ruleId2desc.TryGetValue(patternId, out result);
            return result;
        }

        public IRawGrammar GetExternalGrammar(string scopeName)
        {
            return GetExternalGrammar(scopeName, null);
        }

        public IRawGrammar GetExternalGrammar(string scopeName, IRawRepository repository)
        {
            if (_includedGrammars.TryGetValue(scopeName, out IRawGrammar value))
            {
                return value;
            }
            else if (this._grammarRepository != null)
            {
                IRawGrammar rawIncludedGrammar = this._grammarRepository.Lookup(scopeName);
                if (rawIncludedGrammar != null)
                {
                    this._includedGrammars[scopeName] =
                            InitGrammar(rawIncludedGrammar, repository != null ? repository.GetBase() : null);
                    return this._includedGrammars[scopeName];
                }
            }
            return null;
        }

        private static IRawGrammar InitGrammar(IRawGrammar grammar, IRawRule ruleBase)
        {
            grammar = grammar.Clone();
            if (grammar.GetRepository() == null)
            {
                ((Raw)grammar).SetRepository(new Raw());
            }
            Raw self = new Raw();
            self.SetPatterns(grammar.GetPatterns());
            self.SetName(grammar.GetScopeName());
            grammar.GetRepository().SetSelf(self);
            if (ruleBase != null)
            {
                grammar.GetRepository().SetBase(ruleBase);
            }
            else
            {
                grammar.GetRepository().SetBase(grammar.GetRepository().GetSelf());
            }
            return grammar;
        }

        private IRawGrammar Clone(IRawGrammar grammar)
        {
            return (IRawGrammar)((Raw)grammar).Clone();
        }

        public ITokenizeLineResult TokenizeLine(LineText lineText)
        {
            return TokenizeLine(lineText, null, TimeSpan.MaxValue);
        }

        public ITokenizeLineResult TokenizeLine(LineText lineText, IStateStack prevState, TimeSpan timeLimit)
        {
            return (ITokenizeLineResult)Tokenize(lineText.Memory, (StateStack)prevState, false, timeLimit);
        }

        public ITokenizeLineResult2 TokenizeLine2(LineText lineText)
        {
            return TokenizeLine2(lineText, null, TimeSpan.MaxValue);
        }

        public ITokenizeLineResult2 TokenizeLine2(LineText lineText, IStateStack prevState, TimeSpan timeLimit)
        {
            return (ITokenizeLineResult2)Tokenize(lineText.Memory, (StateStack)prevState, true, timeLimit);
        }

        private AttributedScopeStack _rootScopes;

        // Line tokenizers by nesting depth (capture retokenization nests), reused for every line: tokenizing is
        // serialized per grammar.
        private readonly List<LineTokenizer> _tokenizers = new List<LineTokenizer>();
        private int _tokenizerDepth;
        private LineTokens _lineTokens;
        private LineTokens _binaryLineTokens;

        internal LineTokenizer EnterTokenizer()
        {
            if (_tokenizerDepth == _tokenizers.Count)
            {
                _tokenizers.Add(new LineTokenizer());
            }

            return _tokenizers[_tokenizerDepth++];
        }

        internal void ExitTokenizer() => _tokenizerDepth--;

        private object Tokenize(ReadOnlyMemory<char> lineText, StateStack prevState, bool emitBinaryTokens, TimeSpan timeLimit)
        {
            // The grammar is compiled lazily on first use, and its rules cache and mutate their
            // compiled patterns while tokenizing, so tokenizing is serialized per grammar instance.
            // This lets the same grammar be shared by several threads (e.g. several editors).
            lock (_tokenizeLock)
            {
                return TokenizeCore(lineText, prevState, emitBinaryTokens, timeLimit);
            }
        }

        private object TokenizeCore(ReadOnlyMemory<char> lineText, StateStack prevState, bool emitBinaryTokens, TimeSpan timeLimit)
        {
            if (this._rootId == null)
            {
                GenerateRootId();
            }

            bool isFirstLine;
            if (prevState == null || prevState.Equals(StateStack.NULL))
            {
                isFirstLine = true;
                BasicScopeAttributes rawDefaultMetadata = this._basicScopeAttributesProvider.GetDefaultAttributes();
                ThemeTrieElementRule defaultTheme = rawDefaultMetadata.ThemeData[0];
                int defaultMetadata = EncodedTokenAttributes.Set(0, rawDefaultMetadata.LanguageId,
                        rawDefaultMetadata.TokenType, null, defaultTheme.fontStyle, defaultTheme.foreground,
                        defaultTheme.background);

                string rootScopeName = this.GetRule(this._rootId)?.GetName(ReadOnlyMemory<char>.Empty, null);
                if (rootScopeName == null)
                    return null;
                BasicScopeAttributes rawRootMetadata = this._basicScopeAttributesProvider.GetBasicScopeAttributes(rootScopeName);
                int rootMetadata = AttributedScopeStack.MergeAttributes(defaultMetadata, null, rawRootMetadata);

                // One root scope node per grammar and attributes: the scope nodes pushed under it are reused across
                // documents (AttributedScopeStack caches its children).
                AttributedScopeStack scopeList = _rootScopes;
                if (scopeList == null || scopeList.TokenAttributes != rootMetadata || !string.Equals(scopeList.ScopePath, rootScopeName, StringComparison.Ordinal))
                {
                    scopeList = new AttributedScopeStack(null, rootScopeName, rootMetadata);
                    _rootScopes = scopeList;
                }

                prevState = new StateStack(null, this._rootId, -1, -1, false, null, scopeList, scopeList);
            }
            else
            {
                isFirstLine = false;
                prevState.Reset();
            }

            // Check if we need to append newline

            ReadOnlyMemory<char> effectiveLineText;
            if (lineText.Length == 0 || lineText.Span[lineText.Length - 1] != '\n')
            {
                // Only add \n if the passed lineText didn't have it. The copy is a string, not an array: the scanners
                // reuse each regex's last result only for immutable (string-backed) text.
#if NETSTANDARD2_0
                effectiveLineText = (lineText.ToString() + "\n").AsMemory();
#else
                effectiveLineText = string.Concat(lineText.Span, "\n".AsSpan()).AsMemory();
#endif
            }
            else
            {
                effectiveLineText = lineText;
            }

            int lineLength = effectiveLineText.Length;
            // One line tokens per kind, reused for every line: tokenizing is serialized per grammar.
            LineTokens lineTokens = emitBinaryTokens
                ? _binaryLineTokens ??= new LineTokens(true, _tokenTypeMatchers, _balancedBracketSelectors)
                : _lineTokens ??= new LineTokens(false, _tokenTypeMatchers, _balancedBracketSelectors);
            lineTokens.Reset();
            TokenizeStringResult tokenizeResult = LineTokenizer.TokenizeString(this, effectiveLineText, isFirstLine, 0,
                prevState,
                lineTokens, true, timeLimit);

            if (emitBinaryTokens)
            {
                return new TokenizeLineResult2(lineTokens.GetBinaryResult(tokenizeResult.Stack, lineLength),
                    tokenizeResult.Stack, tokenizeResult.StoppedEarly);
            }

            return new TokenizeLineResult(lineTokens.GetResult(tokenizeResult.Stack, lineLength),
                tokenizeResult.Stack, tokenizeResult.StoppedEarly);
        }

        private void GenerateRootId()
        {
            _isCompiling = true;
            try
            {
                this._rootId = RuleFactory.GetCompiledRuleId(this._rawGrammar.GetRepository().GetSelf(), this,
                        this._rawGrammar.GetRepository());
            }
            finally
            {
                _isCompiling = false;
            }
        }

        private static List<TokenTypeMatcher> GenerateTokenTypeMatchers(Dictionary<string, int> tokenTypes)
        {
            if (tokenTypes == null)
                return new List<TokenTypeMatcher>();

            var result = new List<TokenTypeMatcher>(tokenTypes.Keys.Count);
            foreach (var selector in tokenTypes.Keys)
            {
                foreach (var matcher in Matcher.Matcher.CreateMatchers(selector))
                {
                    result.Add(new TokenTypeMatcher(tokenTypes[selector], matcher.Matcher));
                }
            }

            return result;
        }

        public string GetName()
        {
            return _rawGrammar.GetName();
        }

        public string GetScopeName()
        {
            return _rootScopeName;
        }

        public ICollection<string> GetFileTypes()
        {
            return _rawGrammar.GetFileTypes();
        }

        class GrammarRepository : IGrammarRepository
        {
            private readonly Grammar _grammar;
            internal GrammarRepository(Grammar grammar)
            {
                _grammar = grammar;
            }

            public IRawGrammar Lookup(string scopeName)
            {
                if (scopeName.Equals(_grammar._rootScopeName))
                {
                    return _grammar._rawGrammar;
                }

                return _grammar.GetExternalGrammar(scopeName, null);
            }

            public ICollection<string> Injections(string targetScope)
            {
                return _grammar._grammarRepository.Injections(targetScope);
            }
        }
    }
}