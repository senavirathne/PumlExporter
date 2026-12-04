using System.Text;
using System.Xml;
using System.Xml.Linq;

namespace PumlExporter;

/// <summary>A diagram's text, and the name to show for it in messages and reports.</summary>
public sealed record DiagramFile(string Name, string Content);

/// <summary>The changes, and a picture of them in the format of the compared files.</summary>
public sealed record ComparisonResult(DiagramChanges Changes, string Picture, string Extension);

/// <summary>Compares two versions of a PlantUML class diagram, both .svg pictures or both .puml text.</summary>
public static class Comparison
{
    /// <exception cref="InvalidDataException">A file is not a PlantUML class diagram, or the two are of different kinds.</exception>
    public static ComparisonResult Run(DiagramFile before, DiagramFile after, bool focus = false)
    {
        var kind = KindOf(before);
        if (kind != KindOf(after))
        {
            throw new InvalidDataException("Both files must be the same kind: two .svg pictures, or two .puml text files.");
        }

        return kind == Kind.Svg ? CompareSvg(before, after, focus) : ComparePuml(before, after);
    }

    private enum Kind { Svg, Puml }

    private static Kind KindOf(DiagramFile file)
    {
        var text = file.Content.TrimStart('﻿', ' ', '\t', '\r', '\n');
        if (text.StartsWith('<'))
        {
            return Kind.Svg;
        }

        return text.Contains("@startuml", StringComparison.OrdinalIgnoreCase)
            ? Kind.Puml
            : throw new InvalidDataException($"{file.Name}: this is not a PlantUML diagram. Use the .svg picture PlantUML draws, or the .puml text it draws from.");
    }

    private static ComparisonResult CompareSvg(DiagramFile before, DiagramFile after, bool focus)
    {
        var (changes, picture) = SvgComparison.Compare(ReadSvg(before), ReadSvg(after), focus);
        using var writer = new Utf8StringWriter();
        picture.Save(writer, SaveOptions.DisableFormatting);
        return new ComparisonResult(changes, writer.ToString(), ".svg");
    }

    private static ComparisonResult ComparePuml(DiagramFile before, DiagramFile after)
    {
        var (changes, picture) = PumlComparison.Compare(ReadPuml(before), ReadPuml(after));
        return new ComparisonResult(changes, picture, ".puml");
    }

    private static PumlDiagram ReadPuml(DiagramFile file)
    {
        try
        {
            return PumlDiagram.Parse(file.Content);
        }
        catch (InvalidDataException e)
        {
            throw new InvalidDataException($"{file.Name}: {e.Message}", e);
        }
    }

    private static SvgDiagram ReadSvg(DiagramFile file)
    {
        try
        {
            return SvgDiagram.Read(XDocument.Parse(file.Content, LoadOptions.PreserveWhitespace));
        }
        catch (Exception e) when (e is XmlException or InvalidDataException)
        {
            throw new InvalidDataException($"{file.Name}: {e.Message}", e);
        }
    }

    private sealed class Utf8StringWriter : StringWriter
    {
        public override Encoding Encoding { get; } = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
    }
}
