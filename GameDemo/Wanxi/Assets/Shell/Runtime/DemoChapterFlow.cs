using UnityEngine;
using UnityEngine.SceneManagement;

namespace Wanxi.Game {
    internal static class DemoChapterFlow {
        internal static bool UseLegacyValidation => GameSettings.Testing || ComicPreview.IsValidation;

        internal static void EnterComic(string id) {
            TitleDesk.Visit(id);
            ComicPreview.SelectedAct = System.Array.Find(ComicPreview.Acts, act => act.Id == id);
            Time.timeScale = 1f;
            SceneManager.LoadScene("ComicPreview");
        }

        internal static bool ContinueFrom(string act) {
            if (UseLegacyValidation) return false;
            switch (act) {
                case "studio": EnterComic("meeting"); return true;
                case "meeting": TitleDesk.Visit("flower"); SceneManager.LoadScene("FlowerShop"); return true;
                case "flower": EnterComic("romance"); return true;
                case "romance": EnterComic("daily"); return true;
                case "daily": EnterComic("conflict"); return true;
                case "conflict":
                case "argument": EnterComic("growth"); return true;
                case "growth": EnterComic("reunion"); return true;
                default: return false;
            }
        }
    }
}
