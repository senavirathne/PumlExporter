<h1 align="center">PumlExporter</h1>

<p align="center"><b>See what changed in your software diagrams, at a glance.</b></p>

<p align="center">
Give PumlExporter the old and the new version of a PlantUML class diagram.<br>
You get back one picture: <b>new parts in green</b>, <b>changed parts in amber</b>, <b>removed parts in red</b>.
</p>

<p align="center">
  <a href="#get-started-in-3-steps"><b>Get started</b></a> ·
  <a href="#how-it-works">How it works</a> ·
  <a href="#reading-the-picture">Reading the picture</a> ·
  <a href="#github-pull-requests">GitHub Action</a> ·
  <a href="#questions">Questions</a>
</p>

<p align="center">
  <img src="docs/images/hero.png" alt="A PumlExporter picture: a new class with a green background, a changed class with new lines in green and a removed line struck through in red, and a removed class with a red background">
</p>

## Why PumlExporter?

Software changes all the time, and so do the diagrams that describe it. Two versions of a big diagram can look almost the same, and finding the differences by eye is slow and easy to get wrong.

PumlExporter does the spotting for you:

- **See changes in seconds.** Colours point straight at what's new, what's different and what's gone.
- **Nothing to learn.** Drag in two files and get a picture. No setup, no account.
- **Your diagrams stay private.** Everything happens on your computer. Nothing is uploaded.
- **Your files stay as they are.** PumlExporter only adds new files next to them.
- **Ready to share.** With the picture comes a plain list of the changes for an email, a review or release notes.

## New to class diagrams?

A **class diagram** is a map of a piece of software. Each box is a building block, called a *class*. The lines inside a box are its details, called *members*. The arrows between boxes show how the blocks are connected, called *relationships*.

**PlantUML** is a popular free tool that draws these maps from a short text description. It can save a diagram as a picture (an `.svg` file) or as text (a `.puml` file). PumlExporter works with both.

## How it works

<p align="center">
  <img src="docs/images/how-it-works.png" width="800" alt="Step 1: the old diagram. Step 2: the new diagram. PumlExporter turns them into step 3: one picture of what changed, with added parts in green, changed in amber and removed in red, plus a list you can share">
</p>

1. You give it the **old** version of a diagram and the **new** one.
2. It compares every box, every line inside the boxes and every arrow.
3. You get **one picture of what changed**, plus a **list of the changes** you can share.

## Get started in 3 steps

### 1. Download PumlExporter for your computer

| Your computer | Download |
| --- | --- |
| Windows | [PumlExporter for Windows](https://github.com/senavirathne/PumlExporter/releases/latest/download/PumlExporter-win-x64.exe) |
| Mac with an Apple chip (M1 or newer) | [PumlExporter for Mac, Apple chip](https://github.com/senavirathne/PumlExporter/releases/latest/download/PumlExporter-osx-arm64.zip) |
| Mac with an Intel chip | [PumlExporter for Mac, Intel](https://github.com/senavirathne/PumlExporter/releases/latest/download/PumlExporter-osx-x64.zip) |
| Linux | [PumlExporter for Linux](https://github.com/senavirathne/PumlExporter/releases/latest/download/PumlExporter-linux-x64.zip) |

Not sure which Mac you have? Open the Apple menu and choose **About This Mac**. "Chip: Apple M…" means an Apple chip; "Processor: … Intel" means an Intel chip.

On a Mac or Linux, double-click the downloaded `.zip` file to unpack it.

### 2. Open it

Double-click **PumlExporter**. A small window opens and tells you what to do.

The first time, your computer may warn you, because it hasn't seen this app before:

- **Windows** shows "Windows protected your PC". Choose **More info**, then **Run anyway**.
- **Mac** says the app can't be opened. Open **System Settings**, go to **Privacy & Security**, scroll down, click **Open Anyway** and confirm. Then double-click PumlExporter again.

### 3. Drag in your two diagrams

PumlExporter asks for one file at a time. Drag the **old** diagram into the window and press Enter. Then do the same with the **new** one.

<p align="center">
  <img src="docs/images/step-by-step.png" width="720" alt="The PumlExporter window asking for the old and the new diagram, then listing what changed and where it saved the picture and the report">
</p>

That's it. Next to your new diagram you'll find two new files:

- **`<name>.changes.svg`**, the picture. Double-click it to open it in your web browser.
- **`<name>.changes.md`**, the list of changes. Any text editor can open it.

Want to try it first? The [`samples`](samples) folder has two versions of a real project's diagram, [`axon-before.svg`](samples/axon-before.svg) and [`axon-after.svg`](samples/axon-after.svg), and the [picture](samples/axon-changes.svg) and [list](samples/axon-changes.md) PumlExporter made from them.

## Reading the picture

| What you see | What it means |
| --- | --- |
| 🟩 A box with a green background | A new class |
| Green text, or a thick green arrow | A new line in a class, or a new relationship |
| Amber text | A line that changed: same name, different details |
| 🟥 A box with a red background | A class that was removed |
| Red text with a line through it, or a dashed red arrow | A line or relationship that was removed |
| Small grey text | Nothing changed here |

The picture shows the **new** diagram. When something was removed or changed, the **old** diagram appears above it, so you can see what used to be there. A legend at the top counts every change.

<p align="center">
  <img src="docs/images/full-picture.png" alt="Close-up of a PumlExporter picture: a new class with a green background and two new green arrows pointing to it, and two classes with new lines in green and changed lines in amber">
</p>

**Big diagram?** Ask for the *focus* picture, which shows only the classes that changed. The picture at the top of this page is one. See [More ways to use it](#more-ways-to-use-it).

## Made for

- **Product owners and managers**: see what a release changed, without reading code.
- **Reviewers**: check a change to the design before approving it.
- **Technical writers**: find what to update in the documentation.
- **Teachers and students**: compare a solution with the model answer.
- **New team members**: follow how the design has grown.

## More ways to use it

PumlExporter also takes typed commands, for people comfortable with a terminal. The examples call it `pumlexporter`, its name when installed with `dotnet tool install --global PumlExporter`. With the download, type the downloaded file instead, such as `./PumlExporter` on a Mac or Linux, or `.\PumlExporter-win-x64.exe` on Windows.

| To… | Type |
| --- | --- |
| Compare two diagrams | `pumlexporter old.svg new.svg` |
| Choose where to save the picture | `pumlexporter old.svg new.svg changes.svg` |
| Show only the classes that changed | `pumlexporter old.svg new.svg --focus` |
| Also save the list of changes | `pumlexporter old.svg new.svg --report changes.md` (or `changes.json` for other tools) |
| Compare a file with its last version in git | `pumlexporter diagram.svg --git HEAD` |
| Compare a file between two git versions | `pumlexporter diagram.svg --git v1.0..v2.0` |

### PlantUML text

Give it two `.puml` files and it writes a third, `<name>.changes.puml`: one diagram with both versions in it, in the same colours. Open it in the PlantUML tool you already use to see the picture. The [shop sample](samples/shop-changes.puml) shows what it writes.

### GitHub pull requests

If your team keeps its diagrams on GitHub, PumlExporter can report the diagram changes in every pull request. Add this file to your repository as `.github/workflows/diagram-changes.yml`:

```yaml
name: Diagram changes
on: pull_request
jobs:
  diagrams:
    runs-on: ubuntu-latest
    steps:
      - uses: actions/checkout@v7
        with:
          fetch-depth: 0
      - uses: senavirathne/PumlExporter@v1
        # with:
        #   files: 'docs/*.puml'   # which diagrams to compare; all .puml and .svg files by default
```

Each pull request's check then lists the changes on its summary page, and the pictures come as a download.

## Questions

**Does it change my diagrams?**
No. It reads them and saves new files next to them.

**Does it send my diagrams anywhere?**
No. Everything happens on your computer.

**Which files does it understand?**
PlantUML class diagrams, as `.svg` pictures or as `.puml` text. Both files must be the same kind. Other kinds of diagram, such as sequence diagrams, aren't supported yet.

**Why does a renamed class show up as removed and new?**
PumlExporter recognises classes by their name, so a new name looks like a new class. A line that keeps its name but changes its details shows as changed.

**The picture is very wide.**
Big diagrams make big pictures. Zoom out in your browser, or ask for the focus picture with `--focus`.

**Something doesn't look right.**
[Open an issue](https://github.com/senavirathne/PumlExporter/issues), and attach the two diagrams if you can.

## Spread the word

If PumlExporter saves you time:

- ⭐ **Star this repository** so others can find it.
- 📣 **Show it to your team**, for example in your next design review.
- 💡 **Suggest an improvement** in the [issues](https://github.com/senavirathne/PumlExporter/issues).

## For developers

PumlExporter is a .NET 10 console app with no dependencies beyond .NET.

```sh
dotnet test
dotnet run --project PumlExporter -- samples/axon-before.svg samples/axon-after.svg
```

- `PumlExporter/`: `SvgDiagram` and `PumlDiagram` read diagrams, `DiagramChanges` compares them, `SvgComparison` and `PumlComparison` draw the result, `ChangeReport` writes the list, and `Cli` handles the command line.
- `PumlExporter.Tests/`: xUnit tests.
- Publishing a release such as `v1.0.0`, or pushing that tag, builds the downloads and attaches them to the release; see [`release.yml`](.github/workflows/release.yml). With a `NUGET_API_KEY` secret, it also publishes the dotnet tool. Move the `v1` tag to each new `v1.x.y` release so `@v1` gets it.
