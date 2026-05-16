using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace Plugin.VariableFont.BuildTasks;

public static class FontVariableAxisReader
{
   public static List<string> GetAxes(string fontPath)
   {
      using var fs = File.OpenRead(fontPath);
      using var reader = new BinaryReader(fs);

      ReadUInt32(reader);
      ushort numTables = ReadUInt16(reader);
      fs.Position += 6;

      uint fvarOffset = 0;

      for (int i = 0; i < numTables; i++)
      {
         string tag = Encoding.UTF8.GetString(reader.ReadBytes(4));
         ReadUInt32(reader);
         uint offset = ReadUInt32(reader);
         ReadUInt32(reader);

         if (tag == "fvar")
         {
            fvarOffset = offset;
            break;
         }
      }

      if (fvarOffset == 0)
         return new List<string>();

      fs.Position = fvarOffset;

      ReadUInt16(reader);
      ReadUInt16(reader);
      ushort axesOffset = ReadUInt16(reader);
      fs.Position += 2;
      ushort axisCount = ReadUInt16(reader);

      fs.Position = fvarOffset + axesOffset;

      var axes = new List<string>();

      for (int i = 0; i < axisCount; i++)
      {
         string axisTag = Encoding.UTF8.GetString(reader.ReadBytes(4));
         axes.Add(axisTag);
         fs.Position += 16;
      }

      return axes;
   }

   private static ushort ReadUInt16(BinaryReader br) => BitConverter.ToUInt16(Reverse(br.ReadBytes(2)), 0);
   private static uint ReadUInt32(BinaryReader br) => BitConverter.ToUInt32(Reverse(br.ReadBytes(4)), 0);
   private static byte[] Reverse(byte[] b) { Array.Reverse(b); return b; }
}