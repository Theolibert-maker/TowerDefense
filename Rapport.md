# Rapport — Tower Defense

**Auteurs :** 23032MatthysRafael & Theolibert-maker
**Technologies :** C# / .NET 11 / Avalonia UI 12 / CommunityToolkit.Mvvm / xUnit
**Date de remise :** 20 décembre 2026

## Sommaire

1. [Introduction](#1-introduction)
2. [Fonctionnalité supplémentaire : la vitesse de jeu réglable](#2-fonctionnalité-supplémentaire--la-vitesse-de-jeu-réglable)
3. [Architecture et boucle de jeu](#3-architecture-et-boucle-de-jeu)
4. [Diagramme de classes](#4-diagramme-de-classes)
5. [Diagrammes de séquences](#5-diagrammes-de-séquences)
6. [Diagramme d'activité](#6-diagramme-dactivité)
7. [Design patterns](#7-design-patterns)
8. [Principes SOLID](#8-principes-solid)
9. [Démonstration de l'extensibilité](#9-démonstration-de-lextensibilité)
10. [Tests et organisation du travail](#10-tests-et-organisation-du-travail)
11. [Conclusion](#11-conclusion)

## 1. Introduction

Ce projet a été réalisé en binôme dans le cadre du cours de programmation orientée objet. Le but était de créer un jeu de type Tower Defense en C# avec Avalonia UI, en séparant la logique du jeu de l'interface (MVVM), en utilisant des design patterns et en respectant les principes SOLID.

Le joueur défend sa base, située au bout d'un chemin, contre des vagues d'ennemis. Il dispose d'or au départ pour construire des tours sur les cases constructibles. Chaque ennemi éliminé rapporte de l'or et des points, et chaque vague repoussée donne un bonus. Avec cet or, le joueur construit de nouvelles tours, améliore les tours existantes ou les revend. Un ennemi qui atteint la base disparaît et lui retire des points de vie selon son type. La partie est perdue quand la base n'a plus de vie, et gagnée quand toutes les vagues sont éliminées.

### Contenu du jeu

**Tours** (`Data/Entities/towers.txt`) :

| Tour | Coût | Portée | Dégâts | Cadence | Comportement | Ciblage par défaut |
|------|-----:|-------:|-------:|--------:|--------------|--------------------|
| Tour Archère | 105 | 3,0 | 22 | 0,7 s | Tir simple et rapide | Plus proche |
| Tour de Givre | 100 | 2,7 | 12 | 1,1 s | Ralentit de 50 % pendant 2,5 s | Premier sur le chemin |
| Tour Alchimique | 115 | 2,8 | 10 | 1,2 s | Poison : 10 PV/s pendant 3 s | Premier sur le chemin |
| Tour Canon | 140 | 3,6 | 70 | 2,0 s | Gros dégâts, tir lent | Moins de PV |

Chaque tour a 3 niveaux. Une amélioration ajoute 35 % de dégâts et 0,25 case de portée, et réduit le temps de recharge de 10 %. Une tour revendue rapporte 70 % de l'or investi (construction et améliorations).

**Ennemis** (`Data/Entities/enemies.txt`) :

| Ennemi | PV | Vitesse | Or | Score | Dégâts à la base | Rôle |
|--------|---:|--------:|---:|------:|-----------------:|------|
| Gobelin Éclaireur | 72 | 2,1 | 9 | 40 | 1 | Rapide et fragile |
| Garen | 160 | 1,3 | 15 | 75 | 2 | Soldat équilibré |
| Shrek Prime | 396 | 0,75 | 30 | 160 | 4 | Lent et résistant |
| Ender Dragon | 935 | 0,9 | 72 | 450 | 10 | Très résistant, fait office de boss |

**Niveaux :** « Gare du midi » (5 vagues) et « Porte de Namur » (6 vagues, chemin plus long). La difficulté augmente d'une vague à l'autre : plus d'ennemis, des ennemis plus résistants et des intervalles plus courts.

### Correspondance avec l'énoncé

| Exigence de l'énoncé | Réalisation dans le projet |
|----------------------|----------------------------|
| Carte en cases (chemin, constructible, apparition, base) | `GameMap` et `MapCell`, chargées depuis `Data/Maps/*.txt` par `FileMapLoader` (symboles `S`, `.`, `#`, `X`, `B`) |
| Construire, améliorer, revendre, économie | `GameSession.TryBuildTower`, `TryUpgradeTower`, `TrySellTower` et `PlayerWallet` |
| Au moins 3 types de tours | 4 tours : tir simple, ralentissement, poison, gros dégâts |
| Au moins 3 types d'ennemis | 4 ennemis aux vitesses et PV distincts |
| Vagues successives configurables | `Data/Waves/*.txt`, lus par `FileWaveLoader` et joués par `WaveManager` |
| PV de la base, victoire, défaite | `PlayerBase`, `Enemy.BaseDamage` et `GameSession.EvaluateEndConditions` |
| Stratégies de ciblage modifiables en cours de partie | `ITargetingStrategy` avec 3 stratégies, liste déroulante sur la tour sélectionnée |
| Meilleurs scores persistants | `IHighScoreRepository` et `FileHighScoreRepository` (`highscores.txt`, top 20) |
| Fonctionnalité supplémentaire | Vitesse de jeu réglable (×1 / ×2) |
| Boucle de jeu temps réel, logique testable sans Avalonia | `DispatcherTimer` dans la vue, modèle sans aucune référence à Avalonia, 27 tests xUnit |
| Au moins 2 design patterns | Strategy, Decorator, Factory, Observer |
| Ajout facile de tours, d'ennemis, d'effets et de cartes | Tours, ennemis et vagues décrits dans des fichiers texte, effets ajoutés par décorateur |

## 2. Fonctionnalité supplémentaire : la vitesse de jeu réglable

### Description

Pendant la partie, le bouton « Vitesse : 1x » du HUD fait passer le jeu en vitesse ×2, puis revenir en vitesse normale au clic suivant. Le joueur peut ainsi accélérer les débuts de vague et les vagues faciles, puis revenir en vitesse normale quand la situation devient tendue. La vitesse se combine avec la pause : on peut mettre le jeu en pause, placer ou améliorer des tours, puis reprendre à la vitesse choisie.

### Fonctionnement

La vitesse est un multiplicateur stocké dans `GameSession` (`GameSpeedMultiplier`). Au début de chaque `Update(deltaTime)`, la session calcule un pas de temps mis à l'échelle :

```csharp
double scaledDeltaTime = deltaTime * gameSpeedMultiplier;
```

Ce pas de temps est transmis à tous les sous-systèmes du modèle :

- `WaveManager.Update` : délais d'apparition des ennemis ;
- `Enemy.Move` : déplacement, durée du ralentissement et dégâts du poison ;
- `Tower.UpdateAttack` : temps de recharge des tours ;
- `Projectile.Move` : déplacement des projectiles.

Tout le jeu accélère donc de la même façon, sans changer les règles. À vitesse ×2, une tour tire deux fois plus souvent en temps réel, mais les ennemis avancent aussi deux fois plus vite. L'équilibre de la partie est le même en ×1 et en ×2.

### Répartition des rôles (MVVM)

- **Modèle :** `GameSession.SetGameSpeedMultiplier(double)` refuse toute valeur nulle ou négative (`ArgumentOutOfRangeException`). La propriété `GameSpeedMultiplier` est observable.
- **ViewModel :** `MainWindowViewModel` expose `ToggleGameSpeedCommand`, qui alterne entre 1.0 et 2.0, et le texte du bouton `SpeedButtonText`. La commande est désactivée quand la partie est terminée. Au redémarrage d'un niveau, la vitesse revient à ×1, car une nouvelle `GameSession` est créée.
- **Vue :** le bouton est lié à la commande et à son texte par binding, sans code-behind.

Comme la vitesse n'est qu'un nombre dans le modèle, d'autres paliers (×0,5, ×3) ne demanderaient que de modifier la commande du ViewModel. Le test `MainWindowViewModel_SimulationAndLevelSwitch_ShouldSyncEntitiesAndResetCleanly` vérifie que la commande fait passer la vitesse à ×2.

## 3. Architecture et boucle de jeu

La solution contient deux projets :

- `TowerDefense` : l'application, organisée en couches :
  - `Model/` : la logique du jeu. Elle n'a aucune référence à Avalonia ni à `System.IO`, et dépend uniquement de CommunityToolkit.Mvvm pour les notifications de changement ;
  - `Persistence/` : les implémentations « fichier texte » des interfaces de chargement et de sauvegarde ;
  - `ViewModels/` : l'état affiché et les commandes de l'interface ;
  - `Views/` : la fenêtre Avalonia (XAML) ;
  - `Data/` : les fichiers de configuration, copiés à côté de l'exécutable à la compilation ;
- `TowerDefense.Tests` : les tests unitaires xUnit.

Les dossiers du modèle :

| Dossier | Contenu |
|---------|---------|
| `Model/Core` | `GameSession`, `PlayerWallet`, `PlayerBase`, `GameStatus`, positions et géométrie |
| `Model/Map` | `GameMap`, `MapCell`, `CellType`, `EnemyPath` |
| `Model/Entities` | `Tower`, `Enemy`, `Projectile`, les fiches (`TowerBlueprint`, `EnemyBlueprint`) et les interfaces `ITower`, `IAttacker`, `IMovable`, `IDamageable` |
| `Model/Strategies` | Les stratégies de ciblage |
| `Model/Combat` | Les comportements d'attaque et leurs décorateurs |
| `Model/Factories` | Les fabriques de tours et d'ennemis |
| `Model/Waves` | `Wave`, `WaveEntry`, `WaveManager` |
| `Model/Persistence` | Les interfaces de persistance et `HighScoreEntry` |

**La boucle de jeu.** `MainWindow` démarre un `DispatcherTimer` toutes les 33 ms (environ 30 images par seconde). À chaque tick, elle mesure le temps réel écoulé avec un `Stopwatch`, le limite à 0,1 s (pour éviter un saut énorme si la fenêtre est figée), puis appelle `MainWindowViewModel.AdvanceSimulation(dt)`. Le ViewModel appelle `GameSession.Update(dt)`, puis synchronise les ViewModels affichés (ennemis, projectiles, tours, HUD). Le modèle fait évoluer l'état, et l'interface se contente de l'afficher.

**La composition.** Les objets concrets (loaders, dépôt de scores, fabriques) sont tous créés à un seul endroit, `App.axaml.cs`, puis passés par constructeur au `MainWindowViewModel`. Le ViewModel crée ensuite une `GameSession` pour le niveau choisi.

## 4. Diagramme de classes

```mermaid
classDiagram
    class GameSession {
        +GameStatus Status
        +PlayerWallet Wallet
        +PlayerBase Base
        +GameMap Map
        +WaveManager Waves
        +int Score
        +double GameSpeedMultiplier
        +Update(deltaTime)
        +StartNextWave() bool
        +TryBuildTower(position, towerId) bool
        +TryUpgradeTower(position) bool
        +TrySellTower(position) bool
        +TryChangeTowerTargetingStrategy(position, strategie) bool
        +SetGameSpeedMultiplier(multiplicateur)
        +TogglePause()
    }
    class PlayerWallet {
        +int Gold
        +CanAfford(montant) bool
        +Spend(montant)
        +Earn(montant)
    }
    class PlayerBase {
        +int CurrentHealth
        +bool IsDestroyed
        +TakeDamage(degats)
    }
    class GameMap {
        +EnemyPath Path
        +CanBuildAt(position) bool
        +PlaceTower(position, tour)
        +RemoveTower(position) ITower
    }
    class WaveManager {
        +int CurrentWaveNumber
        +bool AllWavesCompleted
        +StartNextWave()
        +Update(dt, chemin, onEnemySpawned)
    }
    class Tower {
        +int Level
        +int Damage
        +double Range
        +Upgrade()
        +SetTargetingStrategy(strategie)
        +UpdateAttack(dt, ennemis, spawnProjectile)
    }
    class Enemy {
        +int CurrentHealth
        +double Speed
        +int BaseDamage
        +TakeDamage(degats)
        +ApplySlow(facteur, duree)
        +ApplyPoison(dps, duree)
        +Move(dt)
    }
    class Projectile {
        +AddOnHitEffect(effet)
        +Move(dt)
    }
    class ITargetingStrategy {
        <<interface>>
        +SelectTarget(origine, portee, candidats) Enemy
    }
    class IAttackBehavior {
        <<interface>>
        +CreateProjectile(origine, cible, degats) Projectile
    }
    class AttackBehaviorDecorator {
        <<abstract>>
    }
    class ITowerFactory {
        <<interface>>
        +CreateTower(towerId, position) Tower
        +CreateTargetingStrategy(type) ITargetingStrategy
    }
    class IEnemyFactory {
        <<interface>>
        +CreateEnemy(enemyId, chemin) Enemy
    }
    class IHighScoreRepository {
        <<interface>>
        +LoadTopScores(nombre)
        +SaveScore(entree)
    }
    class IMapLoader {
        <<interface>>
        +LoadMap(chemin) GameMap
    }
    class IWaveLoader {
        <<interface>>
        +LoadWaves(chemin)
    }
    class MainWindowViewModel {
        +ToggleGameSpeedCommand
        +AdvanceSimulation(dt)
    }

    MainWindowViewModel --> GameSession
    MainWindowViewModel --> IMapLoader
    MainWindowViewModel --> IWaveLoader
    GameSession --> PlayerWallet
    GameSession --> PlayerBase
    GameSession --> GameMap
    GameSession --> WaveManager
    GameSession --> ITowerFactory
    GameSession --> IHighScoreRepository
    GameSession o-- Tower
    GameSession o-- Enemy
    GameSession o-- Projectile
    WaveManager --> IEnemyFactory

    Tower --> ITargetingStrategy
    Tower --> IAttackBehavior
    ITargetingStrategy <|.. NearestEnemyStrategy
    ITargetingStrategy <|.. FirstOnPathStrategy
    ITargetingStrategy <|.. LowestHealthStrategy

    IAttackBehavior <|.. DirectProjectileAttack
    IAttackBehavior <|.. AttackBehaviorDecorator
    AttackBehaviorDecorator o-- IAttackBehavior : enveloppe
    AttackBehaviorDecorator <|-- SlowingAttackDecorator
    AttackBehaviorDecorator <|-- PoisonAttackDecorator
    IAttackBehavior ..> Projectile : crée
    Projectile --> Enemy : cible

    ITowerFactory <|.. ConfigurableTowerFactory
    IEnemyFactory <|.. ConfigurableEnemyFactory
    ConfigurableTowerFactory ..> Tower : crée
    ConfigurableEnemyFactory ..> Enemy : crée

    IHighScoreRepository <|.. FileHighScoreRepository
    IMapLoader <|.. FileMapLoader
    IWaveLoader <|.. FileWaveLoader
```

`GameSession` ne connaît pas les loaders : c'est `MainWindowViewModel` qui les appelle pour construire la session. `GameSession` reçoit une carte, des vagues et des fabriques déjà prêtes, ce qui permet de la tester avec des données créées en mémoire.

## 5. Diagrammes de séquences

### Un tick de la boucle de jeu

Une Tour de Givre détecte un ennemi, choisit sa cible avec sa stratégie, crée un projectile décoré, puis le projectile applique ses dégâts et son effet.

```mermaid
sequenceDiagram
    participant Timer as MainWindow (DispatcherTimer)
    participant VM as MainWindowViewModel
    participant Session as GameSession
    participant Tour as Tower
    participant Strat as ITargetingStrategy
    participant Attaque as SlowingAttackDecorator
    participant Proj as Projectile
    participant Ennemi as Enemy

    Timer->>VM: AdvanceSimulation(dt)
    VM->>Session: Update(dt)
    Session->>Session: scaledDt = dt × vitesse
    Session->>Ennemi: Move(scaledDt)
    Session->>Tour: UpdateAttack(scaledDt, ennemis, spawnProjectile)
    Tour->>Strat: SelectTarget(position, portée, ennemis)
    Strat-->>Tour: ennemi ciblé
    alt cible trouvée et rechargement terminé
        Tour->>Attaque: CreateProjectile(origine, cible, dégâts)
        Attaque->>Attaque: projectile de base (DirectProjectileAttack)
        Attaque->>Proj: AddOnHitEffect(ApplySlow)
        Attaque-->>Tour: projectile
        Tour-->>Session: spawnProjectile(projectile)
    end
    Session->>Proj: Move(scaledDt)
    alt le projectile atteint la cible
        Proj->>Ennemi: TakeDamage(dégâts)
        Proj->>Ennemi: ApplySlow(0.5, 2.5)
    end
    opt l'ennemi est mort
        Session->>Session: Wallet.Earn(or), Score += points
    end
    Session->>Session: EvaluateEndConditions()
    VM->>VM: synchroniser les ViewModels et le HUD
```

### Changement de vitesse (fonctionnalité supplémentaire)

```mermaid
sequenceDiagram
    actor Joueur
    participant Vue as MainWindow
    participant VM as MainWindowViewModel
    participant Session as GameSession

    Joueur->>Vue: clic sur « Vitesse : 1x »
    Vue->>VM: ToggleGameSpeedCommand.Execute()
    VM->>Session: SetGameSpeedMultiplier(2.0)
    Session->>Session: vérifie multiplicateur > 0
    VM-->>Vue: PropertyChanged(SpeedButtonText)
    Vue-->>Joueur: bouton « Vitesse : 2x »
    Note over Vue,Session: aux ticks suivants, Update(dt) utilise dt × 2
```

## 6. Diagramme d'activité

Déroulement complet d'une partie :

```mermaid
flowchart TD
    A([Lancement du jeu]) --> B[Charger les tours et ennemis depuis Data/Entities]
    B --> C[Choisir le niveau et saisir son nom]
    C --> D[Charger la carte et les vagues, créer la GameSession]
    D --> E[Construire, améliorer, revendre des tours ou changer leur ciblage]
    E --> F[Lancer la vague suivante]
    F --> G[Les ennemis apparaissent et avancent, les tours tirent]
    G --> H{Un ennemi atteint la base ?}
    H -- oui --> I[La base perd des PV selon le type d'ennemi]
    H -- non --> J{La base a encore de la vie ?}
    I --> J
    J -- non --> K[Défaite]
    J -- oui --> L{Vague terminée ?}
    L -- non --> G
    L -- oui --> M[Bonus d'or et de score de fin de vague]
    M --> N{Dernière vague et plus d'ennemi ?}
    N -- non --> E
    N -- oui --> O[Victoire]
    K --> P[Enregistrer le score dans highscores.txt]
    O --> P
    P --> Q[Afficher les meilleurs scores]
    Q --> R{Rejouer ?}
    R -- oui --> C
    R -- non --> S([Fin])
```

À tout moment pendant une vague, le joueur peut mettre le jeu en pause ou changer la vitesse (×1 / ×2). Dans ce cas, chaque étape de la boucle utilise le pas de temps multiplié par la vitesse.

## 7. Design patterns

### 7.1 Strategy — le ciblage des tours

**Problème :** une tour doit pouvoir choisir sa cible de plusieurs façons, et l'énoncé demande que le joueur puisse changer ce choix en cours de partie. Sans pattern, `Tower` contiendrait un `switch` sur le type de ciblage, qu'il faudrait modifier à chaque nouvelle règle.

**Solution :** le ciblage est une interface `ITargetingStrategy` avec trois implémentations dans `Model/Strategies/`, qui couvrent les exemples de l'énoncé :

| Classe | Règle | Énoncé |
|--------|-------|--------|
| `NearestEnemyStrategy` | ennemi le plus proche de la tour | le plus proche |
| `LowestHealthStrategy` | ennemi avec le moins de PV (le plus avancé en cas d'égalité) | le plus faible |
| `FirstOnPathStrategy` | ennemi qui a parcouru la plus grande distance | le plus avancé |

La tour garde une référence vers sa stratégie et l'appelle à chaque tir :

```csharp
Enemy? target = targetingStrategy.SelectTarget(worldPosition, Range, enemies);
```

Changer de ciblage revient à remplacer cet objet avec `SetTargetingStrategy`, sans modifier `Tower`. Dans l'interface, la liste déroulante de la tour sélectionnée appelle `GameSession.TryChangeTowerTargetingStrategy`.

**Justification :** chaque algorithme de ciblage est isolé dans sa classe et testé séparément (`TargetingStrategies_ShouldSelectExpectedEnemyWithinRange`). Une nouvelle stratégie n'impose aucune modification de `Tower`.

### 7.2 Decorator — les effets d'attaque

**Problème :** avec l'héritage, chaque combinaison d'effets demanderait sa propre classe (`PoisonTower`, `SlowTower`, `PoisonSlowTower`…), et leur nombre exploserait à chaque nouvel effet.

**Solution :** l'attaque est une interface `IAttackBehavior` qui crée un projectile. `DirectProjectileAttack` crée un projectile simple. La classe abstraite `AttackBehaviorDecorator` enveloppe une autre attaque, et ses sous-classes ajoutent chacune un effet au projectile :

```csharp
public override Projectile CreateProjectile(WorldPosition originPosition, Enemy target, int damage)
{
    Projectile projectile = base.CreateProjectile(originPosition, target, damage);
    projectile.AddOnHitEffect(enemy => enemy.ApplySlow(speedMultiplier, durationSeconds));
    return projectile;
}
```

Les décorateurs s'empilent comme des poupées russes. Une attaque qui ralentit et empoisonne s'écrit :

```csharp
IAttackBehavior attaque = new PoisonAttackDecorator(
    new SlowingAttackDecorator(new DirectProjectileAttack(11.0), 0.5, 2.5),
    8, 3.0);
```

**Justification :** toutes les tours restent des instances de la même classe `Tower`. Les effets se combinent à l'exécution, depuis le fichier de configuration (`Slow`, `Poison`, `SlowPoison`), et un nouvel effet est une seule nouvelle classe. Le test `DecoratedAttackBehavior_ShouldApplyDirectDamageSlowAndPoisonOnImpact` vérifie la combinaison des deux décorateurs.

### 7.3 Factory — la création des tours et des ennemis

**Problème :** construire une tour demande d'assembler sa fiche, sa stratégie de ciblage et sa chaîne de décorateurs. Ce code ne doit pas être répété dans `GameSession` ni dans l'interface, et le jeu ne doit pas dépendre de la liste des types existants.

**Solution :** `ConfigurableTowerFactory` (derrière `ITowerFactory`) crée une tour à partir de son identifiant (`"frost"`) : elle lit la fiche, crée la stratégie et assemble les décorateurs selon la colonne d'effet. `ConfigurableEnemyFactory` (derrière `IEnemyFactory`) crée les ennemis demandés par `WaveManager`. Les fabriques sont remplies avec les fiches lues dans les fichiers, et le catalogue de tours affiché dans le jeu vient directement de `AvailableBlueprints`.

**Justification :** `GameSession` et `WaveManager` demandent un objet par son identifiant, sans connaître la construction. C'est ce qui permet d'ajouter une tour ou un ennemi en ajoutant seulement une ligne dans un fichier.

### 7.4 Observer — la synchronisation modèle → interface

**Problème :** l'interface doit se mettre à jour quand l'or, la vie de la base ou la position d'un ennemi changent, sans que le modèle connaisse l'interface.

**Solution :** les classes du modèle héritent de `ObservableObject` (CommunityToolkit.Mvvm) et lèvent `PropertyChanged`. Les listes d'ennemis, de tours et de projectiles sont des `ObservableCollection`, exposées en lecture seule. Les ViewModels et les bindings Avalonia s'abonnent à ces notifications.

## 8. Principes SOLID

### Responsabilité unique (S)

Chaque classe a un seul rôle :

- `PlayerWallet` gère l'or et `PlayerBase` la vie de la base ;
- `GameMap` gère la grille et les cases occupées ;
- `WaveManager` gère l'apparition des ennemis et `GameSession` les règles de la partie ;
- `FileMapLoader`, `FileWaveLoader` et `FileBlueprintLoader` lisent chacun un format de fichier ;
- le rythme de la boucle est donné par le `DispatcherTimer` de `MainWindow`.

Côté interface, chaque élément affiché a son ViewModel (`MapCellViewModel`, `EnemyViewModel`, `TowerVisualViewModel`, `ProjectileViewModel`, `TowerCatalogItemViewModel`).

**Justification :** une modification du format des fichiers ne touche que le loader concerné, et une règle de jeu ne touche que le modèle. Les classes sont petites et testables une à une.

### Ouvert/fermé (O)

Le jeu est ouvert à l'ajout de contenu, et fermé à la modification de ses classes centrales :

- une nouvelle tour, un nouvel ennemi ou une nouvelle vague s'ajoutent dans les fichiers de `Data/`, sans aucun code ;
- une nouvelle stratégie de ciblage ou un nouvel effet s'ajoutent par une nouvelle classe, sans modifier `Tower`, `Projectile` ni `GameSession`.

**Justification :** les classes centrales, déjà testées, n'ont pas à être retestées pour chaque ajout. Seule la fabrique doit apprendre le nouveau mot-clé de fichier qui désigne un nouvel effet ou une nouvelle stratégie.

Substitution de Liskov (L)

Chaque implémentation d'une interface peut remplacer le type attendu sans casser le comportement de la classe qui l'utilise :

- les implémentations de ITargetingStrategy respectent le même contrat pour choisir une cible à portée ou signaler l'absence de cible ;
- un comportement simple (DirectProjectileAttack) et un comportement décoré (SlowingAttackDecorator) sont interchangeables derrière IAttackBehavior, chaque décorateur déléguant l'attaque enveloppée avant d'ajouter son effet ;
- les implémentations de IHighScoreRepository et des loaders (IMapLoader, IWaveLoader, IBlueprintLoader) sont interchangeables tant qu'elles respectent leur contrat, ce qui permet par exemple de passer un faux dépôt de scores en mémoire dans WaveAndSessionTests.

Justification : Tower et GameSession n'ont pas à vérifier le type concret des objets injectés pour fonctionner correctement (TargetingStrategies_ShouldSelectExpectedEnemyWithinRange, DecoratedAttackBehavior_ShouldApplyDirectDamageSlowAndPoisonOnImpact).

### Ségrégation des interfaces (I)

Les entités exposent de petites interfaces selon leur rôle : `IMovable` (ennemis et projectiles), `IDamageable` (ennemis), `IAttacker` (tours) et `ITower`. La carte ne manipule que `ITower`, qui ne donne accès qu'aux informations utiles à la carte et à l'affichage.

### Inversion des dépendances (D)

Les abstractions de persistance (`IMapLoader`, `IWaveLoader`, `IBlueprintLoader`, `IHighScoreRepository`) sont dans `Model/Persistence/`, et leurs implémentations fichier dans `Persistence/`. Le modèle dépend des interfaces, jamais de `System.IO`. De même, `GameSession` dépend de `ITowerFactory` et `IEnemyFactory`, et `Tower` dépend de `ITargetingStrategy` et `IAttackBehavior`. Les objets concrets sont créés une seule fois dans `App.axaml.cs`, puis injectés par constructeur.

**Justification :** dans les tests, `GameSession` reçoit un faux dépôt de scores en mémoire (`WaveAndSessionTests`). On pourrait remplacer les fichiers texte par du JSON ou une base de données sans toucher au modèle.

## 9. Démonstration de l'extensibilité

### Ajouter un nouveau type de tour

Il suffit d'ajouter une ligne dans `Data/Entities/towers.txt` :

```text
// Id;Nom;BuildCost;BaseRange;BaseDamage;BaseCooldownSeconds;ProjectileSpeed;MaximumLevel;BaseUpgradeCost;DefaultTargetingType;EffectType
sniper;Tour Sniper;160;5.5;90;2.5;20.0;3;90;LowestHealth;None
```

Aucune ligne de code n'est modifiée. Au prochain lancement :

1. `FileBlueprintLoader` lit la nouvelle fiche ;
2. `ConfigurableTowerFactory` l'ajoute à `AvailableBlueprints` ;
3. la tour apparaît dans le catalogue de l'interface et peut être construite, améliorée, revendue et changer de ciblage comme les autres.

Les effets existants se réutilisent directement dans la dernière colonne : `None`, `Slow:facteur:durée`, `Poison:dps:durée` ou `SlowPoison` (ralentit et empoisonne).

### Ajouter un nouveau type d'ennemi

Il suffit d'ajouter une ligne dans `Data/Entities/enemies.txt` :

```text
// Id;Nom;MaximumHealth;BaseSpeed;GoldReward;ScoreReward;BaseDamage
troll;Troll des Cavernes;600;0.6;45;250;6
```

puis de l'utiliser dans une vague de `Data/Waves/level_1_waves.txt` :

```text
// SPAWN;EnemyId;Nombre;Intervalle;DélaiInitial
SPAWN;troll;3;1.5;0.0
```

Aucune ligne de code n'est modifiée : `ConfigurableEnemyFactory` connaît le nouveau type, et `WaveManager` vérifie au chargement que chaque ennemi d'une vague existe bien.

### Ajouter un nouvel effet

On crée un décorateur dans `Model/Combat/`, sans modifier aucune classe existante du combat :

```csharp
public class BurnAttackDecorator : AttackBehaviorDecorator
{
    public BurnAttackDecorator(IAttackBehavior wrappedBehavior)
        : base(wrappedBehavior)
    {
    }

    public override Projectile CreateProjectile(WorldPosition originPosition, Enemy target, int damage)
    {
        Projectile projectile = base.CreateProjectile(originPosition, target, damage);
        projectile.AddOnHitEffect(enemy => enemy.ApplyPoison(15, 1.5));
        return projectile;
    }
}
```

puis on associe un mot-clé (`Burn`) à cette classe dans `ConfigurableTowerFactory.CreateAttackBehavior`. Une nouvelle stratégie de ciblage suit le même chemin : une classe qui implémente `ITargetingStrategy`, puis un nom reconnu dans `CreateTargetingStrategy`.

### Ajouter une nouvelle carte

Une carte est un fichier texte dans `Data/Maps/` :

```text
WIDTH;10
HEIGHT;6
STARTING_GOLD;220
BASE_HEALTH;12
GRID_START
##########
S...######
###.######
###....###
######...B
##########
GRID_END
WAYPOINT;0;1
WAYPOINT;3;1
...
```

`S` = apparition, `.` = chemin, `#` = constructible, `X` = bloqué, `B` = base. Les `WAYPOINT` donnent le trajet suivi par les ennemis. On l'accompagne d'un fichier de vagues dans `Data/Waves/`, puis on déclare le niveau (un `LevelOptionViewModel`) dans la liste de `App.axaml.cs`.

## 10. Tests et organisation du travail

### Tests unitaires

Les 27 tests xUnit de `TowerDefense.Tests` passent (`dotnet test`). Ils tournent sans ouvrir de fenêtre Avalonia :

| Fichier | Ce qui est testé |
|---------|------------------|
| `MapAndPathTests` | positions, géométrie, chemin, règles de construction sur la carte |
| `EconomyBaseAndEnemyTests` | or, PV de la base, déplacement des ennemis, ralentissement et poison |
| `CombatAndStrategyTests` | stratégies de ciblage, décorateurs, amélioration et revente, recharge des tours |
| `WaveAndSessionTests` | fabriques, construction/amélioration/revente, partie complète jusqu'à la victoire, défaite |
| `PersistenceTests` | lecture des fichiers de tours, d'ennemis, de cartes et de vagues, sauvegarde des scores |
| `ViewModelTests` | initialisation, scénario complet dans l'interface, simulation, vitesse et changement de niveau |

### Organisation avec Git

Le dépôt compte une trentaine de commits répartis entre les deux membres du binôme. Le travail a été découpé par couche, avec des commits courts et nommés selon leur contenu :

- **Modèle de base :** positions, géométrie, carte, chemin, porte-monnaie, base, ennemis ;
- **Combat :** tours, projectiles, stratégies de ciblage, comportements d'attaque et décorateurs ;
- **Vagues et partie :** `WaveManager`, `GameSession`, statut de la partie ;
- **Persistance :** fichiers de données et loaders ;
- **Interface :** ViewModels, vue principale, lancement de l'application ;
- **Finitions :** correction de la carte, noms des niveaux, équilibrage de la difficulté.

Chaque étape a été accompagnée de ses tests (par exemple `MapAndPathTests` avec la carte, `WaveAndSessionTests` avec la session).

## 11. Conclusion

Le jeu répond à l'énoncé. Il est jouable du choix du niveau jusqu'à l'enregistrement du score, avec :

- une carte en cases chargée depuis un fichier ;
- quatre tours que l'on peut construire, améliorer et revendre ;
- quatre ennemis et des vagues configurables ;
- un ciblage modifiable en cours de partie ;
- des effets de ralentissement et de poison ;
- une vitesse de jeu réglable.

La séparation entre le modèle et l'interface nous a permis de tester toute la logique sans lancer le jeu, et de travailler en parallèle avec Git et GitHub. Les patterns Strategy, Decorator et Factory rendent le moteur de combat flexible : la plupart des ajouts se font dans les fichiers de données, sans toucher au code.

Les principales difficultés ont été la synchronisation entre le modèle et l'affichage à chaque tick, la gestion des ennemis tués par un projectile ou par le poison sans compter deux fois la récompense, et l'équilibrage de la difficulté des vagues.

Le projet a aussi des limites, qui sont autant de pistes d'amélioration :

- tous les ennemis suivent le même chemin au sol : un ennemi volant pourrait être ajouté avec une stratégie de déplacement (`IMovementStrategy`) ;
- les niveaux sont déclarés dans `App.axaml.cs` : ils pourraient être détectés automatiquement en parcourant `Data/Maps/` ;
- le modèle pourrait être déplacé dans son propre projet (`TowerDefense.Core`) pour que le compilateur garantisse son indépendance vis-à-vis d'Avalonia ;
- d'autres paliers de vitesse, un mode sans fin et des effets visuels pour les impacts enrichiraient le jeu.
