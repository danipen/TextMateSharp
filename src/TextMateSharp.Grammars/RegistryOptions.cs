using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

using TextMateSharp.Grammars.Resources;
using TextMateSharp.Internal.Grammars.Reader;
using TextMateSharp.Internal.Themes.Reader;
using TextMateSharp.Internal.Types;
using TextMateSharp.Registry;
using TextMateSharp.Themes;

namespace TextMateSharp.Grammars
{
    public class RegistryOptions : IRegistryOptions
    {
        private readonly ThemeName _defaultTheme;

        private readonly Dictionary<string, GrammarDefinition> _availableGrammars
            = new Dictionary<string, GrammarDefinition>();

        public RegistryOptions(ThemeName defaultTheme)
        {
            _defaultTheme = defaultTheme;
            InitializeAvailableGrammars();
        }

        /// <summary>
        /// load from local folder like structure in project
        /// </summary>
        /// <param name="dirPath"></param>
        /// <param name="overwrite"></param>
        public void LoadFromLocalDir(string dirPath, bool overwrite = false)
        {
            var directories = new DirectoryInfo(dirPath).GetDirectories();
            foreach (var directory in directories)
            {
                var grammar = directory.Name.ToUpper();
                var packageFileInfo = directory.GetFiles("package.json").FirstOrDefault();
                if (packageFileInfo == null)
                    continue;
                LoadFromLocalFile(grammar, packageFileInfo, overwrite);
            }
        }


        /// <summary>
        /// load from local file
        /// </summary>
        /// <param name="grammarName"></param>
        /// <param name="packageJsonFileInfo"></param>
        /// <param name="overwrite"></param>
        public void LoadFromLocalFile(string grammarName, string packageJsonFileInfo, bool overwrite = false)
        {
            LoadFromLocalFile(grammarName, new FileInfo(packageJsonFileInfo), overwrite);
        }

        /// <summary>
        /// load from local file
        /// </summary>
        /// <param name="grammarName"></param>
        /// <param name="packageJsonFileInfo"></param>
        /// <param name="overwrite"></param>
        public void LoadFromLocalFile(string grammarName, FileInfo packageJsonFileInfo, bool overwrite = false)
        {
            if (_availableGrammars.ContainsKey(grammarName) && !overwrite)
            {
                return;
            }

            if (!packageJsonFileInfo.Exists)
                return;
            var baseDir = packageJsonFileInfo.Directory?.FullName ?? string.Empty;
            using (Stream stream = packageJsonFileInfo.OpenRead())
            {
                var definition = GrammarDefinition.Parse(stream);
                if (definition == null)
                {
                    return;
                }

                var contributes = definition.Contributes;
                if (contributes?.Languages != null)
                {
                    foreach (var language in contributes.Languages)
                    {
                        if (string.IsNullOrEmpty(language.ConfigurationFile))
                        {
                            language.Configuration = null;
                            continue;
                        }

                        var path = Path.GetFullPath(Path.Combine(baseDir, language.ConfigurationFile));
                        language.Configuration = LanguageConfiguration.LoadFromLocal(path);
                    }
                }

                if (contributes?.Snippets != null)
                {
                    definition.LanguageSnippets = new LanguageSnippets();
                    foreach (var snippet in contributes.Snippets)
                    {
                        var path = Path.GetFullPath(Path.Combine(baseDir, snippet.Path));
                        var configuration = LanguageSnippets.LoadFromLocal(path);
                        if (configuration == null) continue;
                        definition.LanguageSnippets = configuration;
                        break;
                    }
                }

                if (contributes?.Grammars != null)
                {
                    foreach (var grammar in contributes.Grammars)
                    {
                        if (string.IsNullOrEmpty(grammar.Path.Trim()))
                            continue;
                        var path = Path.GetFullPath(Path.Combine(baseDir, grammar.Path));
                        grammar.Path = path;
                    }
                }


                _availableGrammars.Add(grammarName, definition);
            }
        }

        public List<Language> GetAvailableLanguages()
        {
            List<Language> result = new List<Language>();

            foreach (GrammarDefinition definition in _availableGrammars.Values)
            {
                foreach (Language language in definition.Contributes.Languages)
                {
                    if (language.Aliases == null || language.Aliases.Count == 0)
                        continue;

                    if (!HasGrammar(language.Id, definition.Contributes.Grammars))
                        continue;

                    result.Add(language);
                }
            }

            return result;
        }

        public IEnumerable<GrammarDefinition> GetAvailableGrammarDefinitions()
        {
            return new List<GrammarDefinition>(_availableGrammars.Values);
        }

        public Language GetLanguageByExtension(string extension)
        {
            foreach (GrammarDefinition definition in _availableGrammars.Values)
            {
                foreach (var language in definition.Contributes.Languages)
                {
                    if (language.Extensions == null)
                        continue;

                    foreach (var languageExtension in language.Extensions)
                    {
                        if (extension.Equals(languageExtension,
                                StringComparison.OrdinalIgnoreCase))
                        {
                            return language;
                        }
                    }
                }
            }

            return null;
        }

        public string GetScopeByExtension(string extension)
        {
            foreach (GrammarDefinition definition in _availableGrammars.Values)
            {
                foreach (var language in definition.Contributes.Languages)
                {
                    if (language.Extensions == null)
                        continue;

                    foreach (var languageExtension in language.Extensions)
                    {
                        if (extension.Equals(languageExtension,
                                StringComparison.OrdinalIgnoreCase))
                        {
                            foreach (var grammar in definition.Contributes.Grammars)
                            {
                                if (language.Id == grammar.Language)
                                    return grammar.ScopeName;
                            }

                            foreach (var grammar in definition.Contributes.Grammars)
                            {
                                return grammar.ScopeName;
                            }
                        }
                    }
                }
            }

            return null;
        }

        /// <summary>
        /// Finds the language of a file by its name or path, as VS Code does: a name in a
        /// language's <see cref="Language.Filenames"/> first, then the longest of the
        /// <see cref="Language.FilenamePatterns"/> that matches, then the longest of the
        /// <see cref="Language.Extensions"/> that the name ends with. Case is ignored. A pattern
        /// with a slash, such as <c>**/.git/config</c>, matches the whole path; others match the
        /// file name.
        /// </summary>
        /// <remarks>
        /// When several languages claim a file, the order in which their packages were added
        /// decides, as registration order does in VS Code: the bundled packages come first, then
        /// the packages loaded with <see cref="LoadFromLocalDir"/> or <c>LoadFromLocalFile</c>, in
        /// load order. A file name, or a pattern as long as the longest match, in a later package
        /// wins, so a local package can claim <c>Dockerfile</c> or <c>Dockerfile.*</c> from the
        /// bundled one. An extension as long as the longest match keeps the first package's
        /// language, as <see cref="GetLanguageByExtension"/> does.
        /// </remarks>
        /// <param name="fileName">A file name, such as <c>Makefile</c>, or a path.</param>
        /// <returns>The language, or <c>null</c> if no language claims the file.</returns>
        public Language GetLanguageByFileName(string fileName)
        {
            return FindLanguageByFileName(fileName, out _);
        }

        /// <summary>
        /// Returns the scope of the grammar for a file, found by its name or path as
        /// <see cref="GetLanguageByFileName"/> finds its language: <c>source.makefile</c> for
        /// <c>Makefile</c>, <c>source.dockerfile</c> for <c>Dockerfile.dev</c>, <c>source.cs</c>
        /// for <c>Program.cs</c>.
        /// </summary>
        /// <param name="fileName">A file name, such as <c>Makefile</c>, or a path.</param>
        /// <returns>The scope name, or <c>null</c> if no language with a grammar claims the file.</returns>
        public string GetScopeByFileName(string fileName)
        {
            Language language = FindLanguageByFileName(fileName, out GrammarDefinition definition);
            if (language == null)
                return null;

            // The language's grammar may come from another package: typescript-basics claims
            // tsconfig.json for jsonc, whose grammar is json's
            if (definition.Contributes.Grammars != null)
            {
                foreach (var grammar in definition.Contributes.Grammars)
                {
                    if (language.Id == grammar.Language)
                        return grammar.ScopeName;
                }
            }

            string scope = GetScopeByLanguageId(language.Id);
            if (scope != null)
                return scope;

            // As GetScopeByExtension does, for packages whose grammars name no language
            if (definition.Contributes.Grammars != null)
            {
                foreach (var grammar in definition.Contributes.Grammars)
                {
                    return grammar.ScopeName;
                }
            }

            return null;
        }

        Language FindLanguageByFileName(string fileName, out GrammarDefinition languageDefinition)
        {
            languageDefinition = null;
            if (string.IsNullOrEmpty(fileName))
                return null;

            string path = fileName.Replace('\\', '/');
            string name = path.Substring(path.LastIndexOf('/') + 1);

            Language fileNameMatch = null;
            GrammarDefinition fileNameDefinition = null;

            Language patternMatch = null;
            GrammarDefinition patternDefinition = null;
            int patternLength = 0;

            Language extensionMatch = null;
            GrammarDefinition extensionDefinition = null;
            int extensionLength = 0;

            // Packages in the order they were added: the bundled ones, then the local ones in load
            // order (a Dictionary enumerates in insertion order when nothing is removed). A file
            // name, or a pattern of equal length, registered later wins, as in VS Code, so a local
            // package can take Dockerfile from the bundled one. An extension of equal length keeps
            // the first, as GetLanguageByExtension and GetScopeByExtension do.
            foreach (GrammarDefinition definition in _availableGrammars.Values)
            {
                if (definition.Contributes?.Languages == null)
                    continue;

                foreach (var language in definition.Contributes.Languages)
                {
                    if (language.Filenames != null)
                    {
                        foreach (var languageFileName in language.Filenames)
                        {
                            if (name.Equals(languageFileName, StringComparison.OrdinalIgnoreCase))
                            {
                                fileNameMatch = language;
                                fileNameDefinition = definition;
                            }
                        }
                    }

                    if (language.FilenamePatterns != null)
                    {
                        foreach (var pattern in language.FilenamePatterns)
                        {
                            if ((patternMatch == null || pattern.Length >= patternLength) &&
                                FileNamePattern.IsMatch(pattern, pattern.IndexOf('/') >= 0 ? path : name))
                            {
                                patternMatch = language;
                                patternDefinition = definition;
                                patternLength = pattern.Length;
                            }
                        }
                    }

                    if (language.Extensions != null)
                    {
                        foreach (var extension in language.Extensions)
                        {
                            if (extension.Length > extensionLength &&
                                name.EndsWith(extension, StringComparison.OrdinalIgnoreCase))
                            {
                                extensionMatch = language;
                                extensionDefinition = definition;
                                extensionLength = extension.Length;
                            }
                        }
                    }
                }
            }

            if (fileNameMatch != null)
            {
                languageDefinition = fileNameDefinition;
                return fileNameMatch;
            }

            if (patternMatch != null)
            {
                languageDefinition = patternDefinition;
                return patternMatch;
            }

            languageDefinition = extensionDefinition;
            return extensionMatch;
        }

        public string GetScopeByLanguageId(string languageId)
        {
            if (string.IsNullOrEmpty(languageId))
                return null;

            foreach (GrammarDefinition definition in _availableGrammars.Values)
            {
                // A local package may contribute languages and no grammars
                if (definition.Contributes?.Grammars == null)
                    continue;

                foreach (var grammar in definition.Contributes.Grammars)
                {
                    if (languageId.Equals(grammar.Language))
                        return grammar.ScopeName;
                }
            }

            return null;
        }

        public IRawTheme LoadTheme(ThemeName name)
        {
            return GetTheme(GetThemeFile(name));
        }

        /// <summary>
        /// Returns the scope names of the grammars to inject into <paramref name="scopeName"/>:
        /// those whose package.json lists the scope, or a prefix of it, in injectTo, as VS Code
        /// does (source.js also injects into source.js.jsx). Returns null when there are none.
        /// </summary>
        public ICollection<string> GetInjections(string scopeName)
        {
            if (string.IsNullOrEmpty(scopeName))
                return null;

            List<string> result = null;
            string[] scopeParts = scopeName.Split('.');

            for (int i = 1; i <= scopeParts.Length; i++)
            {
                string subScopeName = string.Join(".", scopeParts, 0, i);

                foreach (GrammarDefinition definition in _availableGrammars.Values)
                {
                    if (definition.Contributes?.Grammars == null)
                        continue;

                    foreach (Grammar grammar in definition.Contributes.Grammars)
                    {
                        if (grammar.InjectTo == null || string.IsNullOrEmpty(grammar.ScopeName))
                            continue;

                        if (!grammar.InjectTo.Contains(subScopeName))
                            continue;

                        if (result == null)
                            result = new List<string>();

                        if (!result.Contains(grammar.ScopeName))
                            result.Add(grammar.ScopeName);
                    }
                }
            }

            return result;
        }

        public IRawTheme GetTheme(string scopeName)
        {
            Stream themeStream = ResourceLoader.TryOpenThemeStream(scopeName.Replace("./", string.Empty));

            if (themeStream == null)
                return null;

            using (themeStream)
            using (StreamReader reader = new StreamReader(themeStream))
            {
                return ThemeReader.ReadThemeSync(reader);
            }
        }

        public IRawGrammar GetGrammar(string scopeName)
        {
            Stream grammarStream = null;
            var grammarFile = GetGrammarFile(scopeName);
            if (grammarFile == null)
            {
                return null;
            }

            if (grammarFile.IsAbsoluteUri)
            {
                if (grammarFile.IsFile)
                {
                    grammarStream = File.OpenRead(grammarFile.LocalPath);
                }
            }
            else
            {
                grammarStream = ResourceLoader.TryOpenGrammarStream(grammarFile.OriginalString);
            }

            if (grammarStream == null)
                return null;

            using (grammarStream)
            {
                return GrammarReader.ReadGrammarSync(grammarStream);
            }
        }

        public IRawTheme GetDefaultTheme()
        {
            return LoadTheme(_defaultTheme);
        }

        void InitializeAvailableGrammars()
        {
            foreach (string grammar in GrammarNames.SupportedGrammars)
            {
                using (Stream stream = ResourceLoader.OpenGrammarPackage(grammar))
                {
                    GrammarDefinition definition = GrammarDefinition.Parse(stream);

                    foreach (var language in definition.Contributes.Languages)
                    {
                        language.Configuration = LanguageConfiguration.Load(
                            grammar,
                            language.ConfigurationFile);
                    }

                    definition.LanguageSnippets = LanguageSnippets.Load(
                        grammar,
                        definition.Contributes);

                    _availableGrammars.Add(grammar, definition);
                }
            }
        }

        Uri GetGrammarFile(string scopeName)
        {
            foreach (string grammarName in _availableGrammars.Keys)
            {
                GrammarDefinition definition = _availableGrammars[grammarName];

                foreach (Grammar grammar in definition.Contributes.Grammars)
                {
                    if (scopeName.Equals(grammar.ScopeName))
                    {
                        var grammarPath = grammar.Path;
                        if (Path.IsPathRooted(grammarPath))
                        {
                            return new Uri(grammarPath);
                        }

                        if (grammarPath.StartsWith("./"))
                            grammarPath = grammarPath.Substring(2);
                        grammarPath = grammarPath.Replace("/", ".");
                        return new Uri(grammarName.ToLower() + "." + grammarPath, UriKind.Relative);
                    }
                }
            }

            return null;
        }

        string GetThemeFile(ThemeName name)
        {
            switch (name)
            {
                case ThemeName.Abbys:
                    return "abyss-color-theme.json";
                case ThemeName.Dark:
                    return "dark_vs.json";
                case ThemeName.DarkPlus:
                    return "dark_plus.json";
                case ThemeName.DimmedMonokai:
                    return "dimmed-monokai-color-theme.json";
                case ThemeName.KimbieDark:
                    return "kimbie-dark-color-theme.json";
                case ThemeName.Light:
                    return "light_vs.json";
                case ThemeName.LightPlus:
                    return "light_plus.json";
                case ThemeName.Monokai:
                    return "monokai-color-theme.json";
                case ThemeName.OneDark:
                    return "onedark-color-theme.json";
                case ThemeName.QuietLight:
                    return "quietlight-color-theme.json";
                case ThemeName.Red:
                    return "Red-color-theme.json";
                case ThemeName.SolarizedDark:
                    return "solarized-dark-color-theme.json";
                case ThemeName.SolarizedLight:
                    return "solarized-light-color-theme.json";
                case ThemeName.TomorrowNightBlue:
                    return "tomorrow-night-blue-color-theme.json";
                case ThemeName.HighContrastLight:
                    return "hc_light.json";
                case ThemeName.HighContrastDark:
                    return "hc_black.json";
                case ThemeName.Dracula:
                    return "dracula-color-theme.json";
                case ThemeName.AtomOneLight:
                    return "atom-one-light-color-theme.json";
                case ThemeName.AtomOneDark:
                    return "atom-one-dark-color-theme.json";
                case ThemeName.VisualStudioLight:
                    return "visual-studio-light-theme.json";
                case ThemeName.VisualStudioDark:
                    return "visual-studio-dark-theme.json";
            }

            return null;
        }

        static bool HasGrammar(string id, List<Grammar> grammars)
        {
            foreach (Grammar grammar in grammars)
            {
                if (id == grammar.Language)
                    return true;
            }

            return false;
        }
    }
}