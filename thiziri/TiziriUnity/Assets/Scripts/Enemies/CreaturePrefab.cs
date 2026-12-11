// =============================================================================
//  CreaturePrefab.cs — repère posé sur les prefabs du bestiaire
//  (Assets/Prefabs/Bestiaire, créés par Tiziri > Bestiaire). Il relie le prefab
//  à sa fiche (enemies.json et CreatureStats) pour l'Inspector et la scène
//  « Bestiaire ». En jeu, les créatures sont construites par Enemy.Spawn et
//  BossBase.SpawnBoss à partir des mêmes données.
// =============================================================================
using UnityEngine;

namespace Tiziri
{
    public class CreaturePrefab : MonoBehaviour
    {
        [Tooltip("Identifiant dans enemies.json")] public string creatureId;
        [Tooltip("Fiche de stats exportée")] public CreatureStats stats;
        [TextArea(2, 6)] public string notes;
    }
}
