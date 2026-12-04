# PumlExporter

Shows what changed between two versions of a PlantUML class diagram. Given both versions as SVG, it writes a copy of the newer one where:

- classes that are not in the older diagram have a filled box,
- members that are new to their class keep their normal style,
- all other text is muted (gray, and 12px instead of PlantUML's default 14px).

## Usage

Requires the .NET 10 SDK.

```sh
dotnet run --project PumlExporter -- samples/axon-before.svg samples/axon-after.svg samples/axon-highlighted.svg
```

Classes are matched by the name PlantUML writes into the SVG (`id="elem_<name>"` in older releases, `data-qualified-name` or `data-entity` in newer ones). Members are matched by their text, so a changed signature shows as a new member and a renamed class as a new class. Removed classes and members are not shown, and relationships are not compared.

## Tests

```sh
dotnet test
```
