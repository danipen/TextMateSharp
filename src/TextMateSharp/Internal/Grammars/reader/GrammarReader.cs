using System.IO;
using System.Text;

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
        /// (.tmLanguage, .plist), whichever the contents are, from the stream's position.
        /// An XML property list is decoded as its encoding declaration says.
        /// The stream is left open.
        /// </summary>
        /// <exception cref="InvalidDataException">The contents hold no dictionary at their root.</exception>
        public static IRawGrammar ReadGrammarSync(Stream stream)
        {
            if (!stream.CanSeek)
            {
                // Looking at the first bytes needs a way back to them
                using (MemoryStream buffer = new MemoryStream())
                {
                    stream.CopyTo(buffer);
                    buffer.Position = 0;
                    return ReadGrammarSync(buffer);
                }
            }

            long origin = stream.Position;
            if (SkipToXmlStart(stream))
            {
                // XmlReader takes the bytes, so the XML declaration's encoding counts
                XMLPListParser<IRawGrammar> xmlParser = new XMLPListParser<IRawGrammar>(false);
                return EnsureGrammar(xmlParser.Parse(stream));
            }

            stream.Position = origin;
            using (StreamReader reader = new StreamReader(stream, Encoding.UTF8, true, 1024, true))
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
        /// Reads past a UTF-8 byte order mark and whitespace, and leaves the stream on
        /// the <c>&lt;</c> that starts the XML, if there is one. UTF-16 text, with its byte
        /// order mark, is left to the text reader.
        /// </summary>
        static bool SkipToXmlStart(Stream stream)
        {
            int b = stream.ReadByte();
            if (b == 0xEF)
            {
                if (stream.ReadByte() != 0xBB || stream.ReadByte() != 0xBF)
                    return false;
                b = stream.ReadByte();
            }
            while (b == ' ' || b == '\t' || b == '\r' || b == '\n')
                b = stream.ReadByte();
            if (b != '<')
                return false;

            stream.Position--;
            return true;
        }
    }
}
