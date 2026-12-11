// =============================================================================
//  CreatureStats.cs — fiche de stats d'une créature, en ScriptableObject.
//  Le jeu lit enemies.json au lancement ; Tiziri > Exporter les ScriptableObjects
//  en fait une copie par créature (Assets/Data/ScriptableObjects/Creatures) pour
//  consulter ou comparer les fiches dans l'Inspector.
// =============================================================================
using System.Collections.Generic;
using UnityEngine;

namespace Tiziri
{
    [CreateAssetMenu(menuName = "Tiziri/Fiche de créature", fileName = "Creature")]
    public class CreatureStats : ScriptableObject
    {
        [Header("Identité")]
        public string id;
        public string displayName;
        public bool boss;
        [Tooltip("Taille du dessin en pixels (64, 72, 80, 96, 128…)")] public int spriteSize = 64;

        [Header("Combat (en cœurs)")]
        public int hp;
        public int damage;
        [Tooltip("Tuiles par seconde")] public float speed;
        [Tooltip("Rayon de détection en tuiles")] public float detection;
        [Tooltip("Secondes entre deux attaques")] public float cooldown;
        public string element, weakTo, immuneTo, inflicts;

        [Header("Butin")]
        public int dirhams;
        public List<string> drops = new List<string>();

        public static CreatureStats From(EnemyDef d)
        {
            var s = CreateInstance<CreatureStats>();
            s.name = d.id;
            s.id = d.id; s.displayName = d.name; s.boss = d.boss; s.spriteSize = d.size;
            s.hp = d.hp; s.damage = d.dmg; s.speed = d.speed; s.detection = d.aggro; s.cooldown = d.cooldown;
            s.element = d.elem; s.weakTo = d.weak; s.immuneTo = d.immune; s.inflicts = d.status;
            s.dirhams = d.money; s.drops = new List<string>(d.drops);
            return s;
        }
    }
}
