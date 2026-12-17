using SimpleJSON;
using System;
using System.Globalization;
using System.IO;

namespace TextMateSharp.Internal.Parser.Json
{
    public class JSONPListParser<T>
    {
        private readonly bool theme;

        public JSONPListParser(bool theme)
        {
            this.theme = theme;
        }

        public T Parse(StreamReader contents)
        {
            return Parse(contents.ReadToEnd());
        }

        internal T Parse(string jsonContent)
        {
            PList<T> pList = new PList<T>(theme);

            JSONNode root = JSON.Parse(jsonContent);

            ProcessNode(root, pList);

            return pList.GetResult();
        }

        private static void ProcessNode(JSONNode node, PList<T> pList)
        {
            if (node == null)
                return;

            if (node.IsArray)
            {
                pList.StartElement("array");
                foreach (JSONNode child in node.Children)
                {
                    ProcessNode(child, pList);
                }
                pList.EndElement("array");
            }
            else if (node.IsObject)
            {
                pList.StartElement("dict");
                foreach (var kvp in node.Linq)
                {
                    pList.StartElement("key");
                    pList.AddString(kvp.Key);
                    pList.EndElement("key");

                    ProcessNode(kvp.Value, pList);
                }
                pList.EndElement("dict");
            }
            else if (node.IsString)
            {
                pList.StartElement("string");
                pList.AddString(node.Value);
                pList.EndElement("string");
            }
            else if (node.IsBoolean)
            {
                // As a plist's <true/> and <false/>
                string tagName = node.AsBool ? "true" : "false";
                pList.StartElement(tagName);
                pList.EndElement(tagName);
            }
            else if (node.IsNumber)
            {
                // As a plist's <integer> or <real>
                double number = node.AsDouble;
                bool isInteger = number == Math.Floor(number) && number >= int.MinValue && number <= int.MaxValue;
                string tagName = isInteger ? "integer" : "real";
                pList.StartElement(tagName);
                pList.AddString(number.ToString(CultureInfo.InvariantCulture));
                pList.EndElement(tagName);
            }
        }
    }
}