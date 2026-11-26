# Settings book 0.16

The user explicitly approved 美术审核/设置书本_2026-11-24/设置书本_封面与内页_待审核.png in conversation. A new production atlas was generated through built-in imagegen from that approved reference, preserving the pink cover, cream blank page, eight purple rings and three muted tabs. The atlas is copied unchanged; install_book.py records six independent UV bounds and the source hash, without raster editing.

SettingsBook composes the parts into a single physical portrait notebook. BoundNotebookLeaf in the replaceable NotebookCurl library keeps the entire left edge fixed at the binding. The original corner-peeling presentation is no longer used. Cover and page fronts/backs are separate graphics, and pages finish behind the pile. Ring geometry never follows page rotation. The runtime captures only the old controls, excluding the fixed rings, before revealing the next category under the old leaf.

Opening consists of a flight from the homepage notebook position, focus/defocus of the desk, and a cover rotation around the rings. Closing reverses those operations. A separable Gaussian blur is calculated once on a small render texture, avoiding offset ghost images and repeated per-frame blur work. The original homepage pixels and clock system remain unchanged outside the focused settings view.

The first chapter always constructs a fresh StudioState when entered; saved lastPage no longer auto-resumes into the ending. The actual painted interactive objects have a gentle opacity pulse while awaiting interaction. Hover/press restores full clarity; completing the action stops the pulse. Reduced-motion preference disables it.

QA covers fixed upper/lower binding positions during a turn, outgoing/return flight phases, category input gating, real sliders, source title art, local drawing masks, chapter reset on re-entry, and the preserved flower chapter.
