# NotebookCurl source and replacement

This game uses a modified portion of Dandarawy/UnityBookPageCurl (LGPL-3.0):
https://github.com/Dandarawy/UnityBookPageCurl

The adapted corner constraint is in NotebookCurlSurface.cs. Modifications are marked in its header. LICENSE contains LGPL-3.0 and COPYING contains GPL-3.0.

Version 0.16 uses BoundNotebookLeaf.cs for fixed left-ring rotation, with independent front and back textures. The earlier corner-curl component remains available in the library but is not used by the active settings page.

The library compiles into the separate **Wanxi.NotebookCurl.dll**, dynamically loaded by the Unity Mono player. Its source and asmdef are included here. You may modify the library and reverse engineer the combined work to debug those modifications. These permissions are not restricted by the application's other terms.

To replace it: use Unity 2022.3.62f3c1, import these source files and asmdef into an empty project with Unity UI installed, compile, and copy the resulting Wanxi.NotebookCurl.dll over Windows/Wanxi_Data/Managed/Wanxi.NotebookCurl.dll. Preserve the assembly name and public interface. Alternatively, use the supplied full Unity project and GameDemo/Build.ps1 to rebuild the demo.

2026-12-12. BoundNotebookLeaf.cs now integrates tangents along each row to curl the paper around the fixed binding. Each patch selects its own face and shading as the page turns.
