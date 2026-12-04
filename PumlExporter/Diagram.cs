namespace PumlExporter;

/// <summary>The classes and relationships of a class diagram, whatever format it was read from.</summary>
public sealed record Diagram(IReadOnlyList<DiagramClass> Classes, IReadOnlyList<Relationship> Relationships);

/// <summary>A class, interface or other entity, with its member lines as the diagram shows them.</summary>
public sealed record DiagramClass(string Name, IReadOnlyList<string> Members);

/// <summary>A line between two classes; <see cref="Label"/> is any text drawn on it.</summary>
public sealed record Relationship(string From, string To, string? Label = null)
{
    public override string ToString() => Label is null ? $"{From} → {To}" : $"{From} → {To} {Label}";
}
