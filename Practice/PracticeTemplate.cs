using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;

namespace ItsFrosti.SpeedrunningMod.Practice
{
    internal static class PracticeTemplate
    {
        internal static Dictionary<string, byte[]> Read(Stream resource)
        {
            if (resource == null) throw new IOException("Embedded End Segment template is missing.");
            using (resource)
            using (var gzip = new GZipStream(resource, CompressionMode.Decompress))
            using (var reader = new BinaryReader(gzip, Encoding.UTF8))
            {
                if (Encoding.ASCII.GetString(reader.ReadBytes(8)) != "SNPRAC01" || reader.ReadInt32() != 2)
                    throw new IOException("Unsupported practice template.");
                var files = new Dictionary<string, byte[]>(StringComparer.Ordinal);
                for (int i = 0; i < 2; i++)
                {
                    string name = reader.ReadString();
                    if ((name != "scene-objects.bin" && name != "global-objects.bin") || files.ContainsKey(name))
                        throw new IOException("Unexpected practice template entry.");
                    int length = reader.ReadInt32();
                    if (length <= 0 || length > 8 * 1024 * 1024) throw new IOException("Invalid practice template size.");
                    byte[] bytes = reader.ReadBytes(length);
                    if (bytes.Length != length) throw new EndOfStreamException("Practice template is incomplete.");
                    files.Add(name, bytes);
                }
                if (reader.BaseStream.ReadByte() != -1) throw new IOException("Trailing practice template data.");
                return files;
            }
        }
    }
}
