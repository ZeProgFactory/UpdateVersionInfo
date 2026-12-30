using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Linq;
using System.Xml.XPath;

namespace UpdateVersionInfo;

public class FileProcessor_Nuget : IFileProcessor
{
   public string Name { get; set; } = "nupkg";

   // - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -

   public bool Check(string filePath)
   {
      return filePath.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase)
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
         var document = XDocument.Load(filePath);
         return document.Root?.Name.LocalName == "Project"
            && (document.Descendants().Any(element => element.Name.LocalName == "IsPackable" && bool.TryParse(element.Value, out var packable) && packable)
               || FindVersionElement(document) != null
               || document.Descendants().Any(element => element.Name.LocalName == "PackageVersion"));
      }
      catch (Exception ex) when (ex is IOException or System.Xml.XmlException or UnauthorizedAccessException)
      {
         return false;
      }
   }

   // - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -

   public Version GetVersion(string filePath)
   {
      XDocument doc = XDocument.Load(filePath);
      var versionElement = FindVersionElement(doc);

      if (versionElement == null)
      {
         return new Version();
      }

      return new Version(versionElement.Value.Trim());
   }

   private static XElement? FindVersionElement(XDocument document)
   {
      foreach (var name in new[] { "AssemblyVersion", "FileVersion", "Version" })
      {
         var element = document.Descendants().FirstOrDefault(candidate => candidate.Name.LocalName == name);
         if (element != null)
         {
            return element;
         }
      }

      return null;
   }

   // - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -

   public string Update(string filePath, Version newVersion)
   {
      XDocument doc = XDocument.Load(filePath);

      if (doc.Root?.Name.LocalName == "Project")
      {
         var propertyGroup = doc.Descendants().FirstOrDefault(element => element.Name.LocalName == "PropertyGroup");
         if (propertyGroup == null)
         {
            propertyGroup = new XElement(doc.Root.Name.Namespace + "PropertyGroup");
            doc.Root.Add(propertyGroup);
         }

         foreach (var name in new[] { "AssemblyVersion", "FileVersion", "Version" })
         {
            var element = doc.Descendants().FirstOrDefault(candidate => candidate.Name.LocalName == name);
            if (element == null)
            {
               propertyGroup.Add(new XElement(propertyGroup.Name.Namespace + name, newVersion.ToString()));
            }
            else
            {
               element.Value = newVersion.ToString();
            }
         }

         doc.Save(filePath);
      }
      else
      {
         return "The XML root element is not Project.";
      }

      return "ok";
   }

   // - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -
}

