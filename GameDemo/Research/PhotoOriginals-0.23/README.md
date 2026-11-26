# Full original Polaroids 0.23

Runtime source art is copied byte-for-byte from ArtLibrary/black-photo.png (563 x 711) and ArtLibrary/red-photo.png (749 x 934), matching the independent originals in the curated art library. See source-records.json for matching SHA-256 hashes.

DeskPhotoSurface now uses the full [0,1] image UV rectangle and original aspect ratio throughout the flight. No source pixels are sampled from the combined homepage for the focused photographs. Transparent corners and the complete painted frame are kept. Only position, uniform scale and rotation animate, with a slight counter-rotation to straighten each original at focus.

Import uses NPOT=None, no texture compression, a 4096 size limit, preserved alpha and bilinear filtering. No resizing, cropping, redrawing or AI upscaling modifies the PNGs. The two original files in ArtLibrary are unchanged.

The 0.22 flight duration, easing, surrounding desk movement, sound, return gesture and input gating remain in use. Both chapters, approved book and live watch remain intact.
