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
        /// <remarks>
        /// The text is already decoded, so an XML property list's encoding declaration
        /// has no effect: read a file or a stream with <see cref="ReadGrammarSync(Stream)"/>
        /// to have it honored.
        /// </remarks>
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

        /// <summary>
        /// Reads a grammar in JSON (.tmLanguage.json) or in an XML property list
        /// (.tmLanguage, .plist), whichever the contents are. An XML property list is
        /// decoded as its encoding declaration says.
        /// </summary>
        /// <exception cref="InvalidDataException">The contents hold no dictionary at their root.</exception>
        public static IRawGrammar ReadGrammarSync(Stream stream)
        {
            byte[] bytes;
            using (MemoryStream buffer = new MemoryStream())
            {
                stream.CopyTo(buffer);
                bytes = buffer.ToArray();
            }

            int start = FindXmlStart(bytes);
            if (start >= 0)
            {
                // XmlReader takes the bytes, so the XML declaration's encoding counts
                XMLPListParser<IRawGrammar> xmlParser = new XMLPListParser<IRawGrammar>(false);
                using (MemoryStream xml = new MemoryStream(bytes, start, bytes.Length - start, false))
                {
                    return EnsureGrammar(xmlParser.Parse(xml));
                }
            }

            using (StreamReader reader = new StreamReader(new MemoryStream(bytes, false)))
            {
                return ReadGrammarSync(reader);
            }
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

        /// <summary>
        /// Returns where the XML starts, past a UTF-8 byte order mark and whitespace,
        /// or -1 if the bytes don't start with <c>&lt;</c> in a single-byte encoding.
        /// UTF-16 text, with its byte order mark, is left to the text reader.
        /// </summary>
        static int FindXmlStart(byte[] bytes)
        {
            int i = 0;
            if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF)
                i = 3;
            while (i < bytes.Length && (bytes[i] == ' ' || bytes[i] == '\t' || bytes[i] == '\r' || bytes[i] == '\n'))
                i++;
            return i < bytes.Length && bytes[i] == '<' ? i : -1;
        }
    }
}
