# Dossier 3D

Le fond animé du site est généré **procéduralement** par Three.js
(`js/background-3d.js`) : particules dorées et motifs géométriques berbères
créés par code, sans aucun modèle externe.

Ce dossier est réservé si vous souhaitez ajouter plus tard :

- des modèles `.glb` / `.gltf` (stèles, objets) pour un fond plus riche ;
- des textures de bruit ou de parchemin ;
- des sprites de particules au format PNG.

## Optimisation

Privilégiez des modèles de moins de 2 Mo et compressez-les avec
[glTF Pipeline](https://github.com/CesiumGS/gltf-pipeline) :
`gltf-pipeline -i modele.glb -o modele.glb --compress draco`
