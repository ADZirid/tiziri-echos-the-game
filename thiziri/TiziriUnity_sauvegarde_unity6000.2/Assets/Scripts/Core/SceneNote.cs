// Simple repère dans la scène : le jeu se construit tout seul au lancement (Game.cs).
using UnityEngine;

namespace Tiziri
{
    public class SceneNote : MonoBehaviour
    {
        [TextArea(3, 8)]
        public string note = "Tiziri : Échos du Tamazgha\nAppuyez sur Play : Game.cs crée les caméras, l'interface et le monde.\nMenu Tiziri > Construire l'exécutable Windows pour générer le jeu.";
    }
}
