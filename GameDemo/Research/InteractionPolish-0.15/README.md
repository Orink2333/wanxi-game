# Interaction polish 0.15

Searched GitHub before implementation on 2026-11-24.

| Area | Project | Decision |
|---|---|---|
| Local drawing reveal | https://github.com/vape/ScratchCard | MIT. Reuse ScratchCardGrid and ScratchCardMask unchanged. Adapt the render-texture mask accumulation to positive ink reveal, interpolate full mouse segments, persist normalized points, stop immediately on release. |
| Alternative scratch | https://github.com/anzy03/Unity-Scratch-Effect | MIT. Examined Scratch.cs. Not selected because it instantiates a mask object each frame and destroys the parent after a timer. |
| Notebook paper | https://github.com/Dandarawy/UnityBookPageCurl | LGPL-3.0. Adapt Book.Calc_C_Position corner constraints into a separate replaceable Wanxi.NotebookCurl library. Use live front-page snapshots, clipped front/back polygons and frame-independent motion. No generated video playback. |
| Interaction cursor | https://github.com/OpportunV/LiveCursor | MIT, examined manual. Unity 6000 minimum, so not imported into the 2022.3 project. Existing LeanTween/PaperHover framework supplies object motion; the chapter adapter adds visible lift/press feedback to actual artwork. |
| Chapter title | Existing team artwork chapter_1.jpg | Copy unchanged. Reuse the installed ChapterWriting shader and stroke-timing builder, adding the team-drawn number 1. No replacement font lettering. |

UpstreamBook.cs.txt and UpstreamScratchUGUI.cs.txt are the inspected upstream source snapshots. Library notices are retained under Assets/ThirdParty and copied into the Windows package. The original flower-chapter scripts and art are outside this change.

NotebookCurl modifications: single-leaf geometry rather than a spread; screenshot UVs match actual canvas coordinates and window aspect; stationary notebook surround; current controls remain crisp and are folded on the old sheet; new controls are already underneath. Opening, closing, forward and backward category changes share the same live geometry and paper sound. Reduced-motion preference bypasses the curl.

Drawing: no two-click completion, no reveal of a whole block at once, no automatic reveal of untouched regions on completion. Coverage is lenient (50% of the small study area) and uses actual brush footprint. Existing completed saves remain compatible; new saves retain their specific drawn paths.

Interaction: persistent instruction sentences are hidden. The note can be lifted through the reading wheel or pointer; moving it into view and returning it are continuous motions. Objects themselves lift on hover/press; attempting to continue before an action briefly nudges its object. Optional controls remain documented in the pause menu.
