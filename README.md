# PumlExporter

PumlExporter is a simple console application that compares two PlantUML-generated
SVG diagrams. The program loads an old diagram and a new one, adjusts the text
color and font size of the new file, then highlights elements that are not
present in the old file.

The entry point demonstrates basic usage:

```csharp
var oldFile = new OldFile.Builder(new RelativeFilePath("axon1.svg")).Build();
var newFile = new NewFile.Builder(new RelativeFilePath("axon2.svg")).Update().Build();
var decorator = new PumalDecorator();
decorator.ExportFile(newFile, oldFile, new RelativeFilePath("axon-colored.svg"));
```

Running the application will save an updated diagram `axon-colored.svg` that
displays new classes or methods with different colors.

## Features
- Parses and modifies SVG files with the [Aspose.SVG](https://products.aspose.com/svg/) library.
- Detects new UML elements in the diagram and highlights them.
- Built with .NET 6 and C# top-level statements.

## Usage
1. Ensure `axon1.svg` and `axon2.svg` are placed in the `PumlExporter` folder.
2. Execute `dotnet run --project PumlExporter` from the repository root.
3. The highlighted output will appear as `axon-colored.svg` in the same folder.

## License
This project is licensed under the AGPL-3.0. See [LICENSE](LICENSE) for details.
