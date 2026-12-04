using System.Text;
using System.Xml;
using System.Xml.Linq;
using PumlExporter;

if (args.Length != 3)
{
    Console.Error.WriteLine("Usage: PumlExporter <before.svg> <after.svg> <output.svg>");
    Console.Error.WriteLine("Draws what changed between <before.svg> and <after.svg>.");
    return 2;
}

try
{
    var (_, picture) = SvgComparison.Compare(Load(args[0]), Load(args[1]));
    using var output = XmlWriter.Create(args[2], new XmlWriterSettings { Encoding = new UTF8Encoding(false) });
    picture.Save(output);
    return 0;
}
catch (Exception e) when (e is IOException or UnauthorizedAccessException or XmlException or InvalidDataException)
{
    Console.Error.WriteLine($"PumlExporter: {e.Message}");
    return 1;
}

static XDocument Load(string path)
{
    using var file = File.OpenRead(path);
    try
    {
        return XDocument.Load(file, LoadOptions.PreserveWhitespace);
    }
    catch (XmlException e)
    {
        throw new XmlException($"{path}: {e.Message}", e);
    }
}
