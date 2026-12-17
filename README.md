# Tower Defense

Jeu de Tower Defense en C# avec Avalonia UI, réalisé en binôme (23032MatthysRafael & Theolibert-maker) pour le projet de POO 2026.

Le joueur défend sa base contre des vagues d'ennemis en construisant, améliorant et revendant des tours. La logique du jeu est séparée de l'interface (MVVM) et testée avec xUnit.

📄 **Le rapport du projet se trouve dans [Rapport.md](Rapport.md).**

## Fonctionnalités

- Carte en cases chargée depuis un fichier (chemin, cases constructibles, apparition, base), 2 niveaux
- 4 tours : Archère (tir rapide), Givre (ralentissement), Alchimique (poison), Canon (gros dégâts)
- Construction, amélioration (3 niveaux) et revente des tours, avec une économie en or
- 4 ennemis aux vitesses, PV, récompenses et dégâts à la base différents
- Vagues successives à difficulté croissante, décrites dans des fichiers texte
- 3 stratégies de ciblage modifiables en cours de partie : plus proche, moins de PV, premier sur le chemin
- Points de vie de la base, victoire et défaite
- Meilleurs scores sauvegardés dans un fichier
- **Fonctionnalité supplémentaire : vitesse de jeu réglable (×1 / ×2)**

## Prérequis

- [.NET 11 SDK](https://dotnet.microsoft.com/download)
- Git

Vérifier l'installation :

```bash
dotnet --version
```

## Lancer le jeu

```bash
git clone https://github.com/Theolibert-maker/TowerDefense.git
cd TowerDefense
dotnet run --project TowerDefense
```

Le projet peut aussi être ouvert dans Visual Studio, Rider ou VS Code avec `TowerDefense.slnx`, en choisissant `TowerDefense` comme projet de démarrage.

## Lancer les tests

```bash
dotnet test
```

Les 27 tests unitaires couvrent la carte, l'économie, les ennemis, le combat, les vagues, la persistance et les ViewModels.

## Comment jouer

1. En haut de la fenêtre, saisir son nom et choisir un niveau (« Gare du midi » ou « Porte de Namur »).
2. Choisir une tour dans le panneau **Construction de tours**, puis cliquer sur une case constructible de la carte pour la construire.
3. Cliquer sur une tour posée pour l'inspecter. Le panneau **Gestion de la tour** permet de l'améliorer, de la revendre ou de changer sa stratégie de ciblage.
4. Cliquer sur **Lancer la vague** quand on est prêt. Les ennemis suivent le chemin vers la base.
5. Pendant la partie :
   - **Pause / Reprendre** fige le jeu, ce qui permet de construire calmement ;
   - **Vitesse : 1x / 2x** accélère tout le jeu ;
   - **Recommencer** relance le niveau.
6. À la fin de la partie (victoire ou défaite), le score est enregistré et le tableau des **meilleurs scores** est mis à jour.

### Tours

| Tour | Coût | Effet | Ciblage par défaut |
|------|-----:|-------|--------------------|
| Tour Archère | 105 | Tir simple et rapide | Plus proche |
| Tour de Givre | 100 | Ralentit de 50 % pendant 2,5 s | Premier sur le chemin |
| Tour Alchimique | 115 | Poison : 10 PV/s pendant 3 s | Premier sur le chemin |
| Tour Canon | 140 | Gros dégâts, tir lent | Moins de PV |

Une amélioration augmente les dégâts, la portée et la cadence de tir. Une tour revendue rapporte 70 % de l'or investi.

### Ennemis

| Ennemi | PV | Vitesse | Dégâts à la base |
|--------|---:|--------:|-----------------:|
| Gobelin Éclaireur | 72 | 2,1 | 1 |
| Garen | 160 | 1,3 | 2 |
| Shrek Prime | 396 | 0,75 | 4 |
| Ender Dragon | 935 | 0,9 | 10 |

### Score

Chaque ennemi éliminé rapporte de l'or et des points. Chaque vague terminée rapporte un bonus d'or (20 + 5 × numéro de la vague) et le double en points.

## Configuration du jeu

Tout le contenu se modifie dans `TowerDefense/Data/`, sans toucher au code. Les lignes qui commencent par `//` sont des commentaires.

| Fichier | Contenu | Format d'une ligne |
|---------|---------|--------------------|
| `Entities/towers.txt` | Types de tours | `Id;Nom;Coût;Portée;Dégâts;Recharge;VitesseProjectile;NiveauMax;CoûtAmélioration;Ciblage;Effet` |
| `Entities/enemies.txt` | Types d'ennemis | `Id;Nom;PV;Vitesse;Or;Score;DégâtsBase` |
| `Maps/level_X.txt` | Carte d'un niveau | grille (`S` apparition, `.` chemin, `#` constructible, `X` bloqué, `B` base) et `WAYPOINT;colonne;ligne` |
| `Waves/level_X_waves.txt` | Vagues d'un niveau | `WAVE;numéro` puis `SPAWN;IdEnnemi;Nombre;Intervalle;DélaiInitial` |

- **Ciblages :** `Nearest`, `LowestHealth` ou `First`.
- **Effets :** `None`, `Slow:facteur:durée`, `Poison:dps:durée` ou `SlowPoison`.

Exemple : ajouter une tour sniper, sans modifier le code.

```text
sniper;Tour Sniper;160;5.5;90;2.5;20.0;3;90;LowestHealth;None
```

Les meilleurs scores sont enregistrés dans `highscores.txt`, à côté de l'exécutable (`TowerDefense/bin/Debug/net11.0/`).

## Structure du projet

```text
TowerDefense/
├── Model/            Logique du jeu, sans dépendance à Avalonia ni aux fichiers
│   ├── Core/         GameSession, PlayerWallet, PlayerBase, positions
│   ├── Map/          GameMap, MapCell, EnemyPath
│   ├── Entities/     Tower, Enemy, Projectile, fiches de configuration
│   ├── Strategies/   Stratégies de ciblage (pattern Strategy)
│   ├── Combat/       Attaques et effets (pattern Decorator)
│   ├── Factories/    Fabriques de tours et d'ennemis (pattern Factory)
│   ├── Waves/        Vagues et WaveManager
│   └── Persistence/  Interfaces de chargement et de sauvegarde
├── Persistence/      Implémentations fichier texte des interfaces
├── ViewModels/       ViewModels (MVVM)
├── Views/            Fenêtre Avalonia et boucle de jeu (DispatcherTimer)
├── Data/             Cartes, vagues, tours, ennemis
└── App.axaml.cs      Assemblage des dépendances au démarrage
TowerDefense.Tests/   Tests unitaires xUnit
Rapport.md            Rapport du projet
```

## Technologies

- C# / .NET 11
- Avalonia UI 12 (thème Fluent)
- CommunityToolkit.Mvvm 8.4
- xUnit 2.9
