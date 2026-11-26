using System;
using UnityEngine;
using UnityEngine.UI;
namespace Wanxi.Game {
    // A tiny live overlay hides only the baked digits, preserving the supplied watch artwork.
    public sealed class DeskClock:MonoBehaviour {
        public Text label;
        string last;
        public string Displayed=>label==null?"":label.text;
        public static string Format(DateTime local)=>local.ToString("HH:mm");
        void OnEnable(){Refresh();}
        void Update(){Refresh();}
        public void Refresh(){if(label==null)return;string now=Format(DateTime.Now);if(now==last)return;last=now;label.text=now;}
    }
}
