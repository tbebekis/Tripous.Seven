# Tripous icons

Each SVG defines the geometry and light colors for one icon. The two item16 resources share one source. The light edge keeps legacy consumers readable on mixed backgrounds. The dark palette removes that edge and uses solid off-white strokes and brighter action colors.

Run `python3 Tools/TripousIcons/render.py` from the repository root on Linux with librsvg and GdkPixbuf installed. The script uses the existing PNG filenames as the export list. To add an icon, add its SVG and a matching PNG in the target directory.

Commit both PNG sets. Keep filenames and native dimensions identical when synchronizing with JavaFX. The application build needs no SVG tools.
