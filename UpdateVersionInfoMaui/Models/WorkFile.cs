using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace UpdateVersionInfo;

public class WorkFile
{
   public required string FilePath { get; set; }
   public string ShortenedFilePath { get; set; } = string.Empty;
   public required IFileProcessor FileProcessor { get; set; }

   // - - -  - - - 

   public override string ToString()
   {
      return $"{System.IO.Path.GetFileName(FilePath)}";
   }
}
