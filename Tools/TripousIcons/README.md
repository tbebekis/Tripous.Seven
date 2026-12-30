# Tripous icons

Original Tripous SVG artwork. Keep the existing PNG filenames for desktop applications and the Web DataForm. The light edge keeps the same transparent image usable on dark toolbars.

Export at the SVG's native size. For example, from the repository root on Linux with librsvg and GdkPixbuf installed, run

```bash
for file in Tripous/Images/*.png Tripous.Avalon.Desktop/Images16/*.png; do
    name=$(basename "$file" .png)
    gdk-pixbuf-thumbnailer -s "$(case "$name" in *16|Tree_*) echo 16 ;; *) echo 32 ;; esac)" "Tools/TripousIcons/$name.svg" "$file"
done
```

The two item16 resources share one source. Commit the rendered files and synchronize them with JavaFX. The application build needs no SVG tools.
