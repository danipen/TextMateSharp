using System.IO;

using TextMateSharp.Internal.Parser.Json;
using TextMateSharp.Internal.Parser.Xml;
using TextMateSharp.Internal.Types;

namespace TextMateSharp.Internal.Grammars.Reader
{
    public static class GrammarReader
    {
        /// <summary>
        /// Reads a grammar in JSON (.tmLanguage.json) or in an XML property list
        /// (.tmLanguage, .plist), whichever the contents are.
        /// </summary>
        /// <exception cref="InvalidDataException">The contents hold no dictionary at their root.</exception>
        public static IRawGrammar ReadGrammarSync(StreamReader reader)
        {
            string contents = reader.ReadToEnd();

            int start = SkipLeadingWhitespace(contents);
            if (start < contents.Length && contents[start] == '<')
            {
                // XmlReader refuses anything before the XML declaration
                XMLPListParser<IRawGrammar> xmlParser = new XMLPListParser<IRawGrammar>(false);
                using (StringReader stringReader = new StringReader(contents.Substring(start)))
                {
                    return EnsureGrammar(xmlParser.Parse(stringReader));
                }
            }

            JSONPListParser<IRawGrammar> parser = new JSONPListParser<IRawGrammar>(false);
            return EnsureGrammar(parser.Parse(contents));
        }

        static IRawGrammar EnsureGrammar(IRawGrammar grammar)
        {
            if (grammar == null)
                throw new InvalidDataException("The grammar is empty: it holds no dictionary.");
            return grammar;
        }

        static int SkipLeadingWhitespace(string contents)
        {
            int i = 0;
            while (i < contents.Length && (contents[i] == '\uFEFF' || char.IsWhiteSpace(contents[i])))
                i++;
            return i;
        }
    }
}
