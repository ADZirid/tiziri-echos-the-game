// =============================================================================
//  QuestManager.cs — quêtes (démarrage, accomplissement, journal) et notifications.
// =============================================================================
using System.Collections.Generic;
using UnityEngine;

namespace Tiziri
{
    public class QuestManager : MonoBehaviour
    {
        public static QuestManager I;
        public readonly Dictionary<string, string> states = new Dictionary<string, string>();   // id -> active|done
        public readonly List<string> order = new List<string>();
        public string tracked = "";

        void Awake() { I = this; }

        public void ResetAll() { states.Clear(); order.Clear(); tracked = ""; }

        public string StateOf(string id) { string s; return states.TryGetValue(id, out s) ? s : "none"; }

        public void StartQuest(string id)
        {
            if (StateOf(id) != "none") return;
            states[id] = "active";
            order.Add(id);
            tracked = id;
            QuestDef q;
            string title = DB.Quests.TryGetValue(id, out q) ? q.title : id;
            Game.Notify("Nouvelle quête : " + title);
            AudioManager.I.Sfx("quest");
        }

        public void Complete(string id)
        {
            if (StateOf(id) == "done") return;
            if (StateOf(id) == "none") order.Add(id);
            states[id] = "done";
            QuestDef q;
            string title = DB.Quests.TryGetValue(id, out q) ? q.title : id;
            Game.Notify("Quête accomplie : " + title);
            AudioManager.I.Sfx("quest");
            if (tracked == id)
            {
                tracked = "";
                for (int i = order.Count - 1; i >= 0; i--) if (StateOf(order[i]) == "active") { tracked = order[i]; break; }
            }
        }

        public string TrackedTitle
        {
            get
            {
                QuestDef q;
                return !string.IsNullOrEmpty(tracked) && DB.Quests.TryGetValue(tracked, out q) ? q.title : "";
            }
        }
    }
}
