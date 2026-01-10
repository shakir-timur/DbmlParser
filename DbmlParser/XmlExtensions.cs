using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;

namespace DbmlParser
{
    public static class XmlExtensions
    {
        public static IEnumerable<XElement> NamedDescendants(this XElement element, string name)
        {
            XName fullName = XName.Get(name, element.Name.NamespaceName);

            return element.Descendants(fullName);
        }

        public static string NamedAttribute(this XElement element, string attrName)
        {
            // XName fullName = XName.Get(attrName, element.Name.NamespaceName);
            return element.Attribute(attrName)?.Value;
        }

        public static XElement NamedDescendant(this XDocument document, string attrName)
        {
            XName fullName = XName.Get(attrName, document.Root.Name.NamespaceName);
            return document.Descendants(fullName).FirstOrDefault();
        }
    }
}
