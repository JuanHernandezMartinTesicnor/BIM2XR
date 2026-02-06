using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Servidor;


internal class FileReader
{
    public static List<string> GetAllFilesInFolder(string folder)
    {
        List<string> filesInFolder = new List<string>();


        if (Directory.Exists(folder))
        {
            string[] files = Directory.GetFiles(folder, "*");
            foreach (string file in files)
            {
                string newFilePath = file.Replace(folder, "").TrimStart(Path.DirectorySeparatorChar);
                newFilePath = Path.Combine(folder, newFilePath);
                filesInFolder.Add(newFilePath);
            }
        }
        else
        {
            Console.WriteLine("The folder does not exist.");
            Console.WriteLine(folder);
        }

        return filesInFolder;
    }

    public static List<string> GetAllSubfoldersInFolder(string folder)
    {
        List<string> subfoldersInFolder = new List<string>();
        if (Directory.Exists(folder))
        {
            string[] subfolders = Directory.GetDirectories(folder, "*", SearchOption.TopDirectoryOnly);
            foreach (string subfolder in subfolders)
            {
                string newFolderPath = subfolder.Replace(folder, "").TrimStart(Path.DirectorySeparatorChar);
                newFolderPath = Path.Combine(folder, newFolderPath);
                subfoldersInFolder.Add(newFolderPath);
            }
        }
        else
        {
            Console.WriteLine("The folder does not exist.");
            Console.WriteLine(folder);
        }
        return subfoldersInFolder;
    }

    public static string ReadAsciiLine(BinaryReader reader)
    {
        List<byte> bytes = new List<byte>();
        byte b;
        while ((b = reader.ReadByte()) != '\n')
        {
            bytes.Add(b);
        }
        return System.Text.Encoding.ASCII.GetString(bytes.ToArray());
    }

    public static void ReadBinaryPlyFile(string filePath, List<List<double>> allPoints, List<List<double>> allNormals)
    {
        using (var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read))
        using (var reader = new BinaryReader(stream))
        {
            bool headerEnded = false;
            int vertexCount = 0;

            while (!headerEnded)
            {
                string line = FileReader.ReadAsciiLine(reader);
                if (line.StartsWith("element vertex"))
                {
                    var parts = line.Split(' ');
                    vertexCount = int.Parse(parts[2]);
                }
                else if (line.Trim() == "end_header")
                {
                    headerEnded = true;
                }
            }

            for (int i = 0; i < vertexCount; i++)
            {
                double x = reader.ReadDouble();
                double y = reader.ReadDouble();
                double z = reader.ReadDouble();

                double nx = reader.ReadDouble(); // nx
                double ny = reader.ReadDouble(); // ny
                double nz = reader.ReadDouble(); // nz

                reader.ReadByte(); // red
                reader.ReadByte(); // green
                reader.ReadByte(); // blue

                allPoints.Add(new List<double> { x, y, z });
                allNormals.Add(new List<double> { nx, ny, nz });
            }
        }
    }

    public static List<String> ChangePathToNames(List<String> paths)
    {
        List<String> names = new List<String>();
        foreach (String path in paths)
        {
            names.Add(Path.GetFileName(path));
        }
        return names;
    }
}

