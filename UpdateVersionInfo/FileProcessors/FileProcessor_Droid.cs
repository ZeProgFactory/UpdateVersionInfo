using System;
using System.IO;
using System.Xml.Linq;

namespace UpdateVersionInfo;

public class FileProcessor_Droid : IFileProcessor
{
   public string Name { get; set; } = "Droid";

   // - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -

   public bool Check(string filePath)
   {
      return filePath.EndsWith("androidmanifest.xml", StringComparison.OrdinalIgnoreCase)
         && !filePath.Contains(@"\obj\", StringComparison.OrdinalIgnoreCase)
         && !filePath.Contains("/obj/", StringComparison.OrdinalIgnoreCase)
         && SubCheck(filePath);
   }

   private bool SubCheck(string filePath)
   {
      try
      {
         // <manifest ...
         XDocument doc = XDocument.Load(filePath);
         var rootElement = doc.Root as XElement;
         if (rootElement != null && rootElement.Name == "manifest") return true;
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
      const string androidNamespace = "http://schemas.android.com/apk/res/android";
      var document = XDocument.Load(filePath);
      var rootElement = document.Root;
      if (rootElement?.Name.LocalName != "manifest")
      {
         throw new InvalidDataException("The XML root element is not manifest.");
      }

      var versionName = rootElement.Attribute(XName.Get("versionName", androidNamespace))
         ?? throw new InvalidDataException("Android manifest is missing android:versionName.");
      return new Version(versionName.Value);
   }

   // - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -

   public string Update(string filePath, Version newVersion)
   {
      const string androidNamespace = "http://schemas.android.com/apk/res/android";
      var document = XDocument.Load(filePath);
      var rootElement = document.Root;
      if (rootElement?.Name.LocalName != "manifest")
      {
         return "The XML root element is not manifest.";
      }

      rootElement.SetAttributeValue(XName.Get("versionCode", androidNamespace), newVersion.Build);
      rootElement.SetAttributeValue(XName.Get("versionName", androidNamespace), newVersion.ToString());
      document.Save(filePath);
      return "ok";
   }

   // - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -

}

