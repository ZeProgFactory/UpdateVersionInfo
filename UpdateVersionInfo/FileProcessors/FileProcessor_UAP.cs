using System;
using System.IO;
using System.Xml.Linq;

namespace UpdateVersionInfo;

public class FileProcessor_UAP : IFileProcessor
{
   public string Name { get; set; } = "UAP  ";

   // - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -

   public bool Check(string filePath)
   {
      return filePath.EndsWith("package.appxmanifest", StringComparison.OrdinalIgnoreCase)
         && !filePath.Contains(@"\obj\", StringComparison.OrdinalIgnoreCase)
         && !filePath.Contains("/obj/", StringComparison.OrdinalIgnoreCase)
         && SubCheck(filePath);
   }

   private bool SubCheck(string filePath)
   {
      try
      {
         XDocument doc = XDocument.Load(filePath);
         var rootElement = doc.Root as XElement;
         if (rootElement != null && rootElement.Name.LocalName == "Package") return true;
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
      var rootElement = document.Root;
      if (rootElement?.Name.LocalName != "Package")
      {
         throw new InvalidDataException("The XML root element is not Package.");
      }

      var identity = rootElement.Elements().FirstOrDefault(element => element.Name.LocalName == "Identity");
      var versionAttribute = identity?.Attribute("Version")
         ?? throw new InvalidDataException("Package manifest Identity is missing its Version attribute.");
      var version = new System.Version(versionAttribute.Value);
      return new Version($"{version.Major}.{version.Minor}.{version.Build}");
   }

   // - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -

   public string Update(string filePath, Version newVersion)
   {
      XDocument doc = XDocument.Load(filePath);
      var rootElement = doc.Root;
      var identity = rootElement?.Elements().FirstOrDefault(element => element.Name.LocalName == "Identity");
      var versionAttribute = identity?.Attribute("Version");

      if (rootElement?.Name.LocalName != "Package")
      {
         return "The XML root element is not Package.";
      }

      if (versionAttribute == null)
      {
         return "The package manifest Identity element has no Version attribute.";
      }

      {

         //if (MainViewModel.Current.AutoVersion)
         //{
         //   string v2 = MainViewModel.Current.IncVersion(v1);

         //   if (!string.IsNullOrEmpty(MainViewModel.Current.sAutoVersionV2))
         //   {
         //      v2 = MainViewModel.Current.sAutoVersionV2;
         //   };

         //   var v = new Version(v2);
         //   v2 = $"{v.Major}.{v.Minor}.{v.Build}.0";

            //   (rootElement.FirstNode as XElement).Attribute("Version").Value = v2;
            //   doc.Save(filePath);

            //   LastMessage = $"{v1} --> {v2}";
            //}
            //else
         {
            string v2 = $"{newVersion.Major}.{newVersion.Minor}.{newVersion.Build}.0";

            versionAttribute.Value = v2;
            doc.Save(filePath);
         };
      };

      return "ok";
   }

   // - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -

}

