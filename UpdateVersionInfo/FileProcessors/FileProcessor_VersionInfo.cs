using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;

namespace UpdateVersionInfo;

public class FileProcessor_VersionInfo : IFileProcessor
{
   public string Name { get; set; } = "VInfo";

   public bool Check(string filePath)
   {
      bool IsOk = true;

      IsOk = IsOk && (filePath.ToLower().EndsWith(@"\versioninfo.cs")
         || filePath.ToLower().EndsWith(@"/versioninfo.cs"));

      return IsOk;
   }

   public Version GetVersion(string filePath)
   {
      var versionLine = File.ReadLines(filePath)
         .Select(line => line.Trim())
         .FirstOrDefault(line => line.StartsWith("//#", StringComparison.Ordinal));

      if (versionLine == null)
      {
         throw new InvalidDataException("VersionInfo.cs has no //# version marker.");
      }

      var versionText = versionLine.Substring(3).Trim();
      if (!System.Version.TryParse(versionText, out var parsedVersion))
      {
         throw new InvalidDataException($"VersionInfo.cs contains an invalid version '{versionText}'.");
      }

      return parsedVersion;
   }

   public string Update(string filePath, Version newVersion)
   {
      var file = GetStringRessource("UpdateVersionInfo.Template.VersionInfo.txt");

      file = file.Replace("#UpdateVersion#", MainViewModel.Current.UpdateVersionInfoVersion);
      file = file.Replace("#Version#", newVersion.ToString());
      file = file.Replace("#BuildDate#", MainViewModel.Current.BuildTimeStamp.ToString("dd.MM.yyyy"));
      file = file.Replace("#BuildTime#", MainViewModel.Current.BuildTimeStamp.ToString("HH:mm"));

      if (MainViewModel.Current.Config.UseIVersionInfo)
      {
         file = file.Replace("#UseIVersionInfo#", ": IVersionInfo");
      }
      else
      {
         file = file.Replace("#UseIVersionInfo#", "");
      };



      try
      {
         System.IO.File.WriteAllText(filePath, file);
      }
      catch (Exception ex)
      {
         return ex.Message;
      };

      return "ok";
   }

   string GetStringRessource(string resourceName)
   {
      var assembly = Assembly.GetExecutingAssembly();
      var stream = assembly.GetManifestResourceStream(resourceName)
         ?? throw new InvalidOperationException($"Embedded resource '{resourceName}' was not found.");

      using (stream)
      using (StreamReader reader = new StreamReader(stream))
      {
         string result = reader.ReadToEnd();
         return result;
      }
   }
}

