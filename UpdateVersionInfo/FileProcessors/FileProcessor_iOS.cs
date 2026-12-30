using System;
using System.IO;
using System.Xml.Linq;
using System.Xml.XPath;

namespace UpdateVersionInfo;

public class FileProcessor_iOS : IFileProcessor
{
   public string Name { get; set; } = "iOS  ";

   // - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -

   public bool Check(string filePath)
   {
      return filePath.EndsWith("info.plist", StringComparison.OrdinalIgnoreCase)
         && !filePath.Contains(@"\obj\", StringComparison.OrdinalIgnoreCase)
         && !filePath.Contains("/obj/", StringComparison.OrdinalIgnoreCase)
         && !filePath.Contains(@"\bin\", StringComparison.OrdinalIgnoreCase)
         && !filePath.Contains("/bin/", StringComparison.OrdinalIgnoreCase)
         && SubCheck(filePath);
   }

   private bool SubCheck(string filePath)
   {
      try
      {
         // <manifest ...
         XDocument doc = XDocument.Load(filePath);
         var rootElement = doc.Root as XElement;

         if (rootElement?.Name.LocalName == "plist")
         {
            if (doc.ToString().Contains("<string>FMWK</string>"))
            {
               // Do nothing it's a lib
               return false;
            };

            return GetPlistString(doc, "CFBundleVersion") != null
               || GetPlistString(doc, "CFBundleShortVersionString") != null;
         };
      }
      catch (System.Xml.XmlException)
      {
      }
      catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
      {
         return false;
      };

      return false;
   }

   // - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -

   public Version GetVersion(string filePath)
   {
      var document = XDocument.Load(filePath);
      if (document.Root?.Name.LocalName != "plist")
      {
         throw new InvalidDataException("The XML root element is not plist.");
      }

      var versionString = GetPlistString(document, "CFBundleVersion")
         ?? GetPlistString(document, "CFBundleShortVersionString");
      if (string.IsNullOrWhiteSpace(versionString))
      {
         throw new InvalidDataException("The plist has no CFBundleVersion or CFBundleShortVersionString.");
      }

      return new Version(versionString.Trim());
   }

   private static XElement? GetPlistDictionary(XDocument document)
   {
      return document.Root?.Elements().FirstOrDefault(element => element.Name.LocalName == "dict");
   }

   private static string? GetPlistString(XDocument document, string key)
   {
      var dictionary = GetPlistDictionary(document);
      var keyElement = dictionary?.Elements().FirstOrDefault(element => element.Name.LocalName == "key" && element.Value == key);
      return keyElement?.ElementsAfterSelf().FirstOrDefault()?.Value;
   }

   private static void SetPlistString(XElement dictionary, string key, string value)
   {
      var keyElement = dictionary.Elements().FirstOrDefault(element => element.Name.LocalName == "key" && element.Value == key);
      var valueElement = keyElement?.ElementsAfterSelf().FirstOrDefault();
      if (valueElement == null)
      {
         dictionary.Add(new XElement(dictionary.Name.Namespace + "key", key));
         dictionary.Add(new XElement(dictionary.Name.Namespace + "string", value));
      }
      else
      {
         valueElement.Value = value;
      }
   }

   public string Update(string filePath, Version newVersion)
   {
      var document = XDocument.Load(filePath);
      if (document.Root?.Name.LocalName != "plist")
      {
         return "The XML root element is not plist.";
      }

      if (document.ToString().Contains("<string>FMWK</string>", StringComparison.Ordinal))
      {
         return "Framework plist files are not updated.";
      }

      var dictionary = GetPlistDictionary(document);
      if (dictionary == null)
      {
         return "The plist has no dict element.";
      }

      SetPlistString(dictionary, "CFBundleVersion", newVersion.ToString());
      SetPlistString(dictionary, "CFBundleShortVersionString", $"{newVersion.Major}.{newVersion.Minor}.{newVersion.Build}");
      document.Save(filePath);
      return "ok";
   }

   // - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -

}

