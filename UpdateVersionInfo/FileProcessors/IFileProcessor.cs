using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace UpdateVersionInfo;

public interface IFileProcessor
{
   string Name { get; set; }

   public bool Check(string file);

   public Version GetVersion(string filePath);

   public string Validate(string filePath)
   {
      if (!File.Exists(filePath))
      {
         return "File does not exist.";
      }

      try
      {
         if (!Check(filePath))
         {
            return "File does not match the expected format.";
         }

         _ = GetVersion(filePath);
         return string.Empty;
      }
      catch (Exception ex)
      {
         return ex.Message;
      }
   }

   public string Update(string filePath, Version newVersion);
}


