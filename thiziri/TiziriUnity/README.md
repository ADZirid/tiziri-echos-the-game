# Tiziri : Échos du Tamazgha — jeu

Projet Unity du jeu d’aventure 2D en vue de dessus et en pixel art. Il met en
scène l’univers de Tiziri et de la mythologie amazighe, avec exploration,
combats, dialogues, quêtes, énigmes et boss. Le projet est en développement :
la build Windows disponible est une préversion, le parcours complet et la
compatibilité sur toutes les machines ne sont pas validés.

## Version et prérequis

- **Unity Editor** : `6000.6.4f1` (voir `ProjectSettings/ProjectVersion.txt`).
- Ouvrir le dossier `thiziri/TiziriUnity` depuis Unity Hub. Unity importe les
  dépendances indiquées dans `Packages/manifest.json`.
- **Universal Render Pipeline** : `17.6.0` ; **Input System** : `1.20.0` ;
  **2D Animation** : `16.0.1` (voir le manifeste pour la liste complète).

## Lancer dans l’éditeur

1. Ajouter `thiziri/TiziriUnity` dans Unity Hub et l’ouvrir avec Unity
   `6000.6.4f1`.
2. Après le chargement, choisir **Tiziri > Lancer le jeu (Play)** dans la barre
   de menus de Unity. Le raccourci est `Ctrl+Maj+T`.

L’outil d’éditeur prépare la scène `Assets/Scenes/Tiziri.unity` et la place dans
les paramètres de build si nécessaire. La scène `Bestiaire.unity` est
également présente.

Pour générer une build Windows 64 bits depuis l’éditeur, choisir
**Tiziri > Construire l’exécutable Windows**. La sortie est créée dans
`Builds/Windows/` ; ce dossier est ignoré par Git. Une archive de test déjà
distribuée avec le site est disponible dans
[`../../tiziri-site/assets/downloads/Tiziri-Windows-20261211.zip`](../../tiziri-site/assets/downloads/Tiziri-Windows-20261211.zip).

## Commandes par défaut

| Action | Touches |
|---|---|
| Déplacement | ZQSD (AZERTY), WASD (QWERTY) ou flèches |
| Sprint | Maj |
| Roulade / esquive | K ou Ctrl |
| Attaque | J ou Espace |
| Interagir / valider | E ou Entrée |
| Objet rapide | F |
| Choisir un emplacement d’objet | 1 à 6 ; C pour passer au suivant |
| Lancer un sort | R ; T pour changer de sort |
| Quitter / menu | Échap |
| Pause | Tab |
| Carte | M |
| Plein écran | F11 |

Les commandes sont modifiables dans **Paramètres > Commandes**. Les menus
acceptent aussi les clics de souris.

## Organisation du projet

Dans `Assets/` :

- `Scenes/` contient les scènes de jeu et du bestiaire.
- `Scripts/` regroupe le code par domaine : joueur, monde, combat, ennemis,
  dialogues, quêtes, sauvegarde, interface et outils d’éditeur.
- `Resources/Data/` contient les données du monde, dialogues, ennemis, objets,
  quêtes et cinématiques.
- `Resources/Art/`, `Resources/Audio/`, `Resources/Shaders/` et `Resources/VFX/`
  contiennent les ressources chargées par le jeu.
- `Sprites/`, `Tiles/`, `Animations/`, `Art/`, `Prefabs/`, `Data/` et
  `Settings/` regroupent les autres ressources et assets Unity.

Le fichier [`LANCER_LE_JEU.txt`](LANCER_LE_JEU.txt) récapitule aussi les
commandes, les réglages et l’emplacement de la sauvegarde locale. Les versions
générées par Unity (`Library/`, `Temp/`, `Logs/`) et les builds ne sont pas
suivies par Git.
