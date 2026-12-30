using System.Diagnostics;
using System.Reflection;
using System.Reflection.Metadata;
using System.Text.Json;

namespace UpdateVersionInfo;

internal class Program
{
   private sealed record FileChange(string File, string Processor, string PreviousVersion, string NewVersion, string Status, string? Error = null);
   private sealed record CommandResult(bool Success, string Message, IReadOnlyList<FileChange> Files);
   private sealed record PlannedChange(WorkFile WorkFile, Version PreviousVersion, Version NewVersion, byte[] OriginalContents);

   static int Main(string[] args)
   {
      MainViewModel.Current.Config.JsonOutput = args.Any(x => x.Equals("--json", StringComparison.OrdinalIgnoreCase));
      args = args.Where(x => !x.Equals("--json", StringComparison.OrdinalIgnoreCase))
         .Select(x => x.Equals("--dry-run", StringComparison.OrdinalIgnoreCase) ? "-sim" : x)
         .ToArray();
      MainViewModel.Current.Config.ShowHelp = args.Any(x => x.Trim().Equals("-?", StringComparison.OrdinalIgnoreCase));

      if (args.Length == 0 || MainViewModel.Current.Config.ShowHelp)
      {
         if (MainViewModel.Current.Config.JsonOutput)
         {
            return WriteResult(true, "Help requested. Run without --json to display usage.", Array.Empty<FileChange>(), 0);
         }

         ShowHeader();
         ShowHelp();
         return 0;
      }

      // - - - check args - - - 

      bool IsParam(string param)
      {
         var propertiesWithAttribute = typeof(Params).GetProperties().Where(prop => Attribute.IsDefined(prop, typeof(ParamAttributes.HelpAttribute)));

         foreach (var prop in propertiesWithAttribute)
         {
            var attribute = prop.GetCustomAttribute<ParamAttributes.HelpAttribute>();

            if (attribute?.Param == param)
            {
               return true;
            }
         }

         return false;
      }

      foreach (var arg in args)
      {
         if (!IsParam(arg))
         {
            return WriteResult(false, $"Unknown parameter '{arg}'.", Array.Empty<FileChange>(), 2);
         }
      }

      // - - - retrieve args - - - 

      MainViewModel.Current.Config.Debug = args.Where(x => x.Trim().ToLower() == "-debug").Count() == 1;
      MainViewModel.Current.Config.Simulation = args.Where(x => x.Trim().ToLower() == "-sim").Count() == 1;
      MainViewModel.Current.Config.ScanAndDisplay = args.Where(x => x.Trim().ToLower() == "-i").Count() == 1;
      MainViewModel.Current.Config.SubFolders = args.Where(x => x.Trim().ToLower() == "-s").Count() == 1;
      MainViewModel.Current.Config.UseIVersionInfo = args.Where(x => x.Trim().ToLower() == "-ui").Count() == 1;
      MainViewModel.Current.Config.BuildTimeStampOnly = args.Where(x => x.Trim().ToLower() == "-tso").Count() == 1;
      MainViewModel.Current.Config.GenerateVersionInfo = args.Where(x => x.Trim().ToLower() == "-gvi").Count() == 1;
      MainViewModel.Current.Config.NewRelease = args.Where(x => x.Trim().ToLower() == "-nr").Count() == 1;

      // - - -  - - - 

      MainViewModel.Current.WorkDir = Directory.GetCurrentDirectory();

      // - - - scan folder(s) - - - 

      // Enumerate all files in the directory ( and subdirectories )
      if (MainViewModel.Current.Config.Debug) Console.Error.WriteLine($"WorkDir {MainViewModel.Current.WorkDir}");

      List<string> scannedFiles;
      try
      {
         scannedFiles = Directory.EnumerateFiles(MainViewModel.Current.WorkDir, "*", MainViewModel.Current.Config.SubFolders ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly).ToList();
         MainViewModel.Current.GetWorkFiles(scannedFiles);
      }
      catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
      {
         return WriteResult(false, $"Could not scan '{MainViewModel.Current.WorkDir}': {ex.Message}", Array.Empty<FileChange>(), 1);
      }

      var matchedPaths = MainViewModel.Current.Files.Select(file => file.FilePath).ToHashSet(StringComparer.OrdinalIgnoreCase);
      var invalidCandidates = scannedFiles
         .Where(path => !path.Contains(@"\obj\", StringComparison.OrdinalIgnoreCase)
            && !path.Contains("/obj/", StringComparison.OrdinalIgnoreCase)
            && !matchedPaths.Contains(path)
            && ((new[] { "AndroidManifest.xml", "Package.appxmanifest", "VersionInfo.cs", "LastUpdate.json", "Info.plist" }
               .Contains(Path.GetFileName(path), StringComparer.OrdinalIgnoreCase)
               && !IsFrameworkPlist(path))
               || IsMalformedProjectFile(path)))
         .Select(path => new FileChange(path, "unknown", string.Empty, string.Empty, "invalid", "File name indicates a supported format, but its contents are malformed or unsupported."))
         .ToList();
      if (invalidCandidates.Count > 0)
      {
         return WriteResult(false, "Malformed or unsupported version files were found; no files were changed.", invalidCandidates, 1);
      }

      // - - - search & read ReleaseVersion.cs - - - 

      var versionInfoFiles = MainViewModel.Current.Files.Where(x => x.FileProcessor is FileProcessor_VersionInfo).ToList();
      if (versionInfoFiles.Count > 1)
      {
         return WriteResult(false, "Found more than one VersionInfo.cs file.", Array.Empty<FileChange>(), 2);
      }

      MainViewModel.Current.Config.HasVersionInfo = versionInfoFiles.Count == 1;

      if (MainViewModel.Current.Config.HasVersionInfo)
      {
         var versionInfoFile = versionInfoFiles[0];
         var validationError = versionInfoFile.FileProcessor.Validate(versionInfoFile.FilePath);
         if (!string.IsNullOrEmpty(validationError))
         {
            var failure = new FileChange(versionInfoFile.FilePath, versionInfoFile.FileProcessor.Name, string.Empty, string.Empty, "invalid", validationError);
            return WriteResult(false, "The master version file failed validation.", new[] { failure }, 1);
         }

         MainViewModel.Current.PrevVersion = versionInfoFile.FileProcessor.GetVersion(versionInfoFile.FilePath);
      }

      // - - -  - - - 

      if (MainViewModel.Current.Config.GenerateVersionInfo)
      {
         var x = new FileProcessor_VersionInfo();

         var filePath = Path.Combine(MainViewModel.Current.WorkDir, "VersionInfo.cs");
         MainViewModel.Current.BuildTimeStamp = DateTime.Now;

         var updateResult = x.Update(filePath, new Version());
         var generated = updateResult.Equals("ok", StringComparison.OrdinalIgnoreCase);
         return WriteResult(generated, generated ? $"Generated '{filePath}'." : updateResult, new[]
         {
            new FileChange(filePath, x.Name, string.Empty, string.Empty, generated ? "updated" : "failed", generated ? null : updateResult)
         }, generated ? 0 : 1);
      }

      // - - -  - - - 

      if (MainViewModel.Current.Files.Count == 0)
      {
         return WriteResult(false, "No supported version files found.", Array.Empty<FileChange>(), 1);
      }

      MainViewModel.Current.BuildTimeStamp = DateTime.Now;
      Environment.SetEnvironmentVariable("BuildDateTime", MainViewModel.Current.BuildTimeStamp.ToString("yyMMdd HHmm"));
      Environment.SetEnvironmentVariable("BuildDate", MainViewModel.Current.BuildTimeStamp.ToString("yyMMdd"));

      Version? masterNewVersion = null;
      if (MainViewModel.Current.Config.HasVersionInfo)
      {
         masterNewVersion = GetNextVersion(MainViewModel.Current.PrevVersion);
      }

      var plannedChanges = new List<PlannedChange>();
      var preflightErrors = new List<FileChange>();

      foreach (var file in MainViewModel.Current.Files)
      {
         try
         {
            var validationError = file.FileProcessor.Validate(file.FilePath);
            if (!string.IsNullOrEmpty(validationError))
            {
               preflightErrors.Add(new FileChange(file.FilePath, file.FileProcessor.Name, string.Empty, string.Empty, "invalid", validationError));
               continue;
            }

            var previousVersion = file.FileProcessor.GetVersion(file.FilePath);
            var nextVersion = masterNewVersion ?? GetNextVersion(previousVersion);
            Environment.SetEnvironmentVariable("PrevVersion", previousVersion.ToString());
            Environment.SetEnvironmentVariable("NewVersion", nextVersion.ToString());

            var originalContents = File.ReadAllBytes(file.FilePath);
            if (!MainViewModel.Current.Config.ScanAndDisplay && !MainViewModel.Current.Config.Simulation)
            {
               using (new FileStream(file.FilePath, FileMode.Open, FileAccess.ReadWrite, FileShare.Read))
               {
               }
            }

            plannedChanges.Add(new PlannedChange(file, previousVersion, nextVersion, originalContents));
         }
         catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or InvalidOperationException or FormatException or System.Xml.XmlException or System.Text.Json.JsonException)
         {
            preflightErrors.Add(new FileChange(file.FilePath, file.FileProcessor.Name, string.Empty, string.Empty, "invalid", ex.Message));
         }
      }

      if (preflightErrors.Count > 0)
      {
         return WriteResult(false, "Preflight failed; no files were changed.", preflightErrors, 1);
      }

      if (MainViewModel.Current.Config.ScanAndDisplay)
      {
         var info = plannedChanges.Select(change => new FileChange(
            change.WorkFile.FilePath,
            change.WorkFile.FileProcessor.Name,
            change.PreviousVersion.ToString(),
            change.PreviousVersion.ToString(),
            "info")).ToList();
         return WriteResult(true, "Version scan complete.", info, 0);
      }

      var isPreview = MainViewModel.Current.Config.Simulation;
      var attemptedChanges = new List<PlannedChange>();
      var results = new List<FileChange>();

      if (!isPreview)
      {
         try
         {
            foreach (var change in plannedChanges)
            {
               attemptedChanges.Add(change);
               var updateResult = change.WorkFile.FileProcessor.Update(change.WorkFile.FilePath, change.NewVersion);
               if (!updateResult.Equals("ok", StringComparison.OrdinalIgnoreCase))
               {
                  throw new IOException($"{change.WorkFile.FilePath}: {updateResult}");
               }
            }
         }
         catch (Exception ex)
         {
            var rollbackErrors = new List<string>();
            foreach (var change in attemptedChanges.AsEnumerable().Reverse())
            {
               try
               {
                  File.WriteAllBytes(change.WorkFile.FilePath, change.OriginalContents);
               }
               catch (Exception rollbackException) when (rollbackException is IOException or UnauthorizedAccessException)
               {
                  rollbackErrors.Add($"{change.WorkFile.FilePath}: {rollbackException.Message}");
               }
            }

            var message = $"Update failed; attempted files were rolled back. {ex.Message}";
            if (rollbackErrors.Count > 0)
            {
               message += $" Rollback failures: {string.Join("; ", rollbackErrors)}";
            }

            var failures = plannedChanges.Select(change => new FileChange(
               change.WorkFile.FilePath,
               change.WorkFile.FileProcessor.Name,
               change.PreviousVersion.ToString(),
               change.NewVersion.ToString(),
               "failed",
               message)).ToList();
            return WriteResult(false, message, failures, 1);
         }
      }

      foreach (var change in plannedChanges)
      {
         var status = isPreview ? "preview" : "updated";
         results.Add(new FileChange(change.WorkFile.FilePath, change.WorkFile.FileProcessor.Name,
            change.PreviousVersion.ToString(), change.NewVersion.ToString(), status));
      }

      var summary = isPreview ? "Preview complete; no files were changed." : "All version files updated.";
      return WriteResult(true, summary, results, 0);
    }

    private static bool IsMalformedProjectFile(string filePath)
    {
       if (!filePath.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase))
       {
          return false;
       }

       try
       {
          _ = System.Xml.Linq.XDocument.Load(filePath);
          return false;
       }
       catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Xml.XmlException)
       {
          return true;
       }
    }

    private static bool IsFrameworkPlist(string filePath)
    {
       if (!Path.GetFileName(filePath).Equals("Info.plist", StringComparison.OrdinalIgnoreCase))
       {
          return false;
       }

       try
       {
          return File.ReadAllText(filePath).Contains("<string>FMWK</string>", StringComparison.Ordinal);
       }
       catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
       {
          return false;
       }
    }

    private static Version GetNextVersion(Version currentVersion)
    {
       var nextVersion = new Version(currentVersion.ToString());
       if (!MainViewModel.Current.Config.BuildTimeStampOnly)
       {
          MainViewModel.Current.NewVersion = nextVersion;
          MainViewModel.Current.IncNewVersion();
          nextVersion = MainViewModel.Current.NewVersion;
       }

       return nextVersion;
    }

    private static int WriteResult(bool success, string message, IReadOnlyList<FileChange> files, int exitCode)
    {
       if (MainViewModel.Current.Config.JsonOutput)
       {
          Console.WriteLine(JsonSerializer.Serialize(new CommandResult(success, message, files), new JsonSerializerOptions(JsonSerializerDefaults.Web)
          {
             WriteIndented = true,
             DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
          }));
       }
       else
       {
          ShowHeader();
          Console.WriteLine(message);
          foreach (var file in files)
          {
             var errorText = file.Error == null ? string.Empty : $"  ERROR: {file.Error}";
             Console.WriteLine($"{file.File}  {file.Processor}  {file.PreviousVersion} --> {file.NewVersion}  [{file.Status}]{errorText}");
          }
       }

       return exitCode;
    }

   // - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -

   /*
  -?                         Shows help/usage information.
  -s                         silent/verbus
  -i                         Displays current version info
  -v, --major=VALUE          auto | A numeric major version number greater
                             than zero.
  -m, --minor=VALUE          A numeric minor number greater than zero.
  -b, --build=VALUE          A numeric build number greater than zero.
  -r, --revision=VALUE       A numeric revision number greater than zero.
      --vi=VALUE             The path to a 'ReleaseVersion.cs' file to update
                             with version information.
  -p, --path=VALUE           scan | The path to a C# file to update with
                             version information.
  -a, --androidManifest=VALUE
                             The path to an android manifest file to update
                             with version information.
  -t, --touchPlist=VALUE     The path to an iOS plist file to update with
                             version information.
  -n, --nuspec=VALUE         The path to an nuspec file to update with
                             version information.
 */

   private static void ShowHelp()
   {
      var propertiesWithAttribute = typeof(Params).GetProperties().Where(prop => Attribute.IsDefined(prop, typeof(ParamAttributes.HelpAttribute)));

      foreach (var prop in propertiesWithAttribute)
      {
         var attribute = prop.GetCustomAttribute<ParamAttributes.HelpAttribute>();

         if (attribute?.IsVisisible == true)
         {
            Console.WriteLine($"   {attribute.Param,-8} {attribute.HelpText}");
         }
      }

      Console.WriteLine("");
   }

   // - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -

   private static void ShowHeader()
   {
      Console.WriteLine("");
      Console.WriteLine($"UpdateVersionInfo - V{MainViewModel.Current.UpdateVersionInfoVersion}");
      Console.WriteLine("");
   }

   // - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -  - -
}
