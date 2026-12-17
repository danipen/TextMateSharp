using System;
using System.Text;
using System.Text.RegularExpressions;

namespace TextMateSharp.Grammars
{
    /// <summary>
    /// Matches the glob patterns of package.json's <c>filenamePatterns</c>: <c>*</c> and <c>?</c>
    /// within a path segment, <c>**</c> across segments, and <c>{a,b}</c> alternatives. Case is ignored.
    /// </summary>
    internal static class FileNamePattern
    {
        internal static bool IsMatch(string pattern, string input)
        {
            try
            {
                return Regex.IsMatch(input, ToRegex(pattern),
                    RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
            }
            catch (ArgumentException)
            {
                // A malformed pattern, such as an unclosed {, matches nothing
                return false;
            }
        }

        static string ToRegex(string pattern)
        {
            StringBuilder result = new StringBuilder("^");
            int openBraces = 0;

            for (int i = 0; i < pattern.Length; i++)
            {
                char c = pattern[i];
                switch (c)
                {
                    case '*':
                        if (i + 1 < pattern.Length && pattern[i + 1] == '*')
                        {
                            i++;
                            if (i + 1 < pattern.Length && pattern[i + 1] == '/')
                            {
                                // **/ matches any number of folders, none included
                                i++;
                                result.Append("(?:.*/)?");
                            }
                            else
                            {
                                result.Append(".*");
                            }
                        }
                        else
                        {
                            result.Append("[^/]*");
                        }
                        break;
                    case '?':
                        result.Append("[^/]");
                        break;
                    case '{':
                        openBraces++;
                        result.Append("(?:");
                        break;
                    case '}' when openBraces > 0:
                        openBraces--;
                        result.Append(')');
                        break;
                    case ',' when openBraces > 0:
                        result.Append('|');
                        break;
                    default:
                        result.Append(Regex.Escape(c.ToString()));
                        break;
                }
            }

            result.Append('$');
            return result.ToString();
        }
    }
}
