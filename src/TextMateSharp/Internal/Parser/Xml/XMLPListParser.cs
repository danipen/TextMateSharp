using System.IO;
using System.Xml;

namespace TextMateSharp.Internal.Parser.Xml
{
    /// <summary>
    /// Reads an XML property list (a TextMate grammar in a .tmLanguage or .plist file),
    /// as JSONPListParser reads JSON, by passing each element to <see cref="PList{T}"/>.
    /// </summary>
    public class XMLPListParser<T>
    {
        private readonly bool theme;

        public XMLPListParser(bool theme)
        {
            this.theme = theme;
        }

        /// <summary>
        /// Reads already decoded text: the XML declaration's encoding has no effect.
        /// </summary>
        public T Parse(TextReader contents)
        {
            using (XmlReader reader = XmlReader.Create(contents, CreateSettings()))
            {
                return Parse(reader);
            }
        }

        /// <summary>
        /// Reads bytes, decoded as the byte order mark or the XML declaration says,
        /// and as UTF-8 if neither does.
        /// </summary>
        public T Parse(Stream contents)
        {
            using (XmlReader reader = XmlReader.Create(contents, CreateSettings()))
            {
                return Parse(reader);
            }
        }

        private static XmlReaderSettings CreateSettings()
        {
            return new XmlReaderSettings
            {
                // A plist declares Apple's DTD; never read or download it
                DtdProcessing = DtdProcessing.Ignore,
                XmlResolver = null,
                IgnoreComments = true,
                IgnoreProcessingInstructions = true,
                // Whitespace inside <string> is part of the value
                IgnoreWhitespace = false
            };
        }

        private T Parse(XmlReader reader)
        {
            PList<T> pList = new PList<T>(theme);
            bool inElement = false;

            while (reader.Read())
            {
                switch (reader.NodeType)
                {
                    case XmlNodeType.Element:
                        inElement = true;
                        pList.StartElement(reader.LocalName);
                        if (reader.IsEmptyElement)
                            pList.EndElement(reader.LocalName);
                        break;

                    case XmlNodeType.EndElement:
                        pList.EndElement(reader.LocalName);
                        break;

                    case XmlNodeType.Text:
                    case XmlNodeType.CDATA:
                    case XmlNodeType.Whitespace:
                    case XmlNodeType.SignificantWhitespace:
                        if (inElement)
                            pList.AddString(reader.Value);
                        break;
                }
            }

            return pList.GetResult();
        }
    }
}
