"""Render both Tripous PNG palettes from the original light SVGs."""

from pathlib import Path
from subprocess import run
from tempfile import TemporaryDirectory
from xml.etree import ElementTree as ET

ART = Path(__file__).resolve().parent
ROOT = ART.parents[1]
DARK = {
    "#36536e": "#edf3fa",
    "#1667b2": "#7cc4ff",
    "#00835c": "#54dfb0",
    "#ae6200": "#ffcb6b",
    "#ce374b": "#ff868d",
}


def dark_svg(source):
    """Remove the light keyline and recolor the remaining strokes."""
    result = []
    for line in source.splitlines():
        if 'stroke="#f4f9ff"' in line:
            continue
        for light, dark in DARK.items():
            line = line.replace(light, dark)
        result.append(line)
    return "\n".join(result) + "\n"


def render(source, dest):
    """Export at the native SVG size without changing the resource name."""
    size = ET.parse(source).getroot().attrib["width"]
    run(["gdk-pixbuf-thumbnailer", "-s", size, source, dest], check=True)


if __name__ == "__main__":
    with TemporaryDirectory() as temp:
        for folder in (ROOT / "Tripous/Images", ROOT / "Tripous.Avalon.Desktop/Images16"):
            (folder / "dark").mkdir(exist_ok=True)
            for png in sorted(folder.glob("*.png")):
                svg = ART / (png.stem + ".svg")
                dark = Path(temp) / svg.name
                dark.write_text(dark_svg(svg.read_text()))
                render(svg, png)
                render(dark, folder / "dark" / png.name)
