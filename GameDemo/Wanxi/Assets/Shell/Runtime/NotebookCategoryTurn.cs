using System;
using UnityEngine;
namespace Wanxi.Game {
    public sealed class NotebookCategoryTurn : MonoBehaviour {
        NotebookMovie film;
        public bool Turning=>film!=null&&film.Busy&&(film.Kind=="turn"||film.Kind=="turn-back");
        public float Progress=>film==null?1:film.Progress;
        public void Build(NotebookMovie movie){film=movie;}
        public void Turn(Action showNext,bool backwards, Action restore){film.Turn(showNext,backwards,restore);}
    }
}
