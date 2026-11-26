# 🧩 Sudoku Pouet 2.0

Refonte complète : architecture modulaire, nouveau design pensé pour le sudoku, 12 modes de jeu
(6 retravaillés + 6 nouveaux), 10 nouvelles fonctionnalités, 10 améliorations et une gestion d'erreurs centralisée.

![Aperçu](docs/apercu.png)

> Ouvre `SudokuPouet.sln` dans Visual Studio 2022 (charge de travail .NET MAUI, .NET 9) et lance sur Android.

---

## 🏗️ Architecture (modulaire)

```
SudokuPouet/
├── Core/                     ← logique pure, AUCUNE dépendance à l'interface
│   ├── Models/               BoardLayout (4×4, 6×6, 9×9, diagonales), Difficulty, SudokuPuzzle
│   ├── Engine/               SudokuSolver, SudokuGenerator, LogicSolver, HintEngine, PuzzleParser
│   ├── Game/                 GameSession (cœur d'une partie), GameSnapshot, ScoreCalculator, GameFactory
│   └── Modes/                IGameMode + GameModeBase + 1 fichier par mode + GameModeCatalog
├── Services/                 SQLite, sauvegarde, stats, succès, réglages, thèmes, vibrations, journal, erreurs
├── Views/
│   ├── Controls/             BoardDrawable (grille dessinée), BoardView, Confettis, Logo, Ui (composants)
│   └── Pages/                Accueil, Nouvelle partie, Jeu, Stats, Succès, Réglages, Tutoriel, Import
└── Resources/Styles/         Couleurs (thème dynamique) + styles
```

**Ajouter un mode** = créer une classe qui hérite de `GameModeBase`, surcharger les règles qui changent,
l'ajouter dans `GameModeCatalog`. Les pages, le tutoriel, les stats et l'écran « Nouvelle partie » le prennent
en compte automatiquement. Les services passent par des interfaces (injection de dépendances dans `MauiProgram`).

---

## 🎮 Les 12 modes

| Mode | Logique |
|---|---|
| 🧩 **Classique** | Sudoku 9×9, toutes les aides, pénalisées au score. |
| ⏱️ **Chrono** *(retravaillé)* | Vrai **compte à rebours** (temps selon les cases à remplir), +5 s par bonne réponse, −15 s par erreur, défaite à 0. |
| 💣 **Explosif** *(retravaillé)* | Des **bombes avec mèche** apparaissent sur des cases vides ; le bon chiffre les désamorce (+100). Sinon BOOM : le bloc est soufflé et tu perds 1 vie sur 3. |
| 👻 **Invisible** *(retravaillé)* | **Mémorise** la grille quelques secondes, puis les chiffres de départ disparaissent (les tiens restent visibles). « Coups d'œil » limités. |
| 🔍 **Énigme** *(retravaillé)* | **Logique pure** : ni indice, ni erreur affichée, ni conflit, ni notes auto. Validations limitées qui disent combien de cases sont fausses, pas lesquelles. |
| 🧸 **Enfants** *(retravaillé)* | Vraies grilles **4×4 / 6×6**, chiffres colorés, indices gratuits, encouragements. |
| 📅 **Défi du jour** *(nouveau)* | Même grille pour tous chaque jour (graine = date), difficulté selon le jour, **série 🔥**. |
| ❤️ **Survie** *(nouveau)* | Chaque erreur coûte une vie (5 en Débutant → 1 en Expert). |
| 🌫️ **Brouillard** *(nouveau)* | On ne voit que les cases autour de la sélection. |
| ✖️ **Sudoku X** *(nouveau)* | Les deux diagonales doivent aussi contenir 1–9 (générateur, solveur et indices les gèrent). |
| 🔹 **Mini 6×6** *(nouveau)* | Partie express, blocs 2×3. |
| 🍃 **Zen** *(nouveau)* | Sans chrono, sans score, sans pénalité. |

---

## ✨ 10 nouvelles fonctionnalités

1. **Annuler / Rétablir** sans limite pratique (historique de coups).
2. **Vrai mode Notes** (mini-candidats dans la case) + **notes automatiques** + nettoyage auto des notes voisines.
3. **Indices intelligents expliqués** : erreur → singleton nu → singleton caché (ligne/colonne/bloc/diagonale) → révélation, avec surbrillance.
4. **Surbrillance** ligne/colonne/bloc, **chiffres identiques** et **conflits** en rouge.
5. **Pavé numérique intelligent** : compteur de chiffres restants, chiffres terminés grisés.
6. **18 succès** à débloquer (Sherlock, Démineur, Mémoire d'éléphant…) avec page dédiée.
7. **Défi du jour** quotidien avec **série** de jours consécutifs.
8. **Tableau de bord statistique** : victoires, taux, séries, records par difficulté, barres par mode, historique filtrable.
9. **Import avancé** (coller, fichier, exemple, aperçu, Sudoku X) et **partage** de la grille en cours.
10. **Célébration** de victoire (vague lumineuse, confettis, étoiles, records, succès) + **retour haptique**.

Bonus : 6 thèmes en direct (+ auto système / jour-nuit), pause qui masque la grille, sélection en glissant le doigt,
fiche des règles au premier lancement de chaque mode, écran toujours allumé, tutoriel avec grille interactive.

## 🔧 10 améliorations

1. **Générateur à solution unique garantie** + difficulté **vérifiée par logique** (Facile/Moyen résolubles sans deviner, Difficile/Expert exigent plus).
2. **Grille dessinée** en une seule `GraphicsView` (au lieu de 81 `Entry`) : blocs 3×3 épais, coins arrondis, responsive, fluide.
3. **Sauvegarde complète et automatique** (cases données, solution, notes, temps, vies, bombes…) → reprise exacte.
4. **Import réellement vérifié** : doublons, nombre d'indices, 0 / plusieurs solutions, estimation de difficulté.
5. **Thèmes appliqués en direct** via `DynamicResource` + page Réglages accessible et complète.
6. **Score et étoiles cohérents** (difficulté × mode − erreurs − indices − temps + bonus du mode).
7. **« Résoudre » devient « Abandonner »** : utilise la vraie solution, partie comptée comme abandonnée.
8. **Base SQLite unique et asynchrone** (plus de blocage de l'interface) + **migration** des anciennes stats.
9. **Navigation corrigée** et retour Android qui sauvegarde avant de quitter.
10. **Gestion d'erreurs centralisée** : `ErrorHandler`, journal fichier partageable, gestionnaires globaux, sauvegarde corrompue détectée et supprimée proprement.

## 🐞 Bugs corrigés de la v1

- Reprise de partie : la solution était **régénérée au hasard** (validation fausse) et toutes les cases devenaient « fixes ».
- Grille importée comparée à une **solution aléatoire** sans rapport.
- `RemoveCells` ne garantissait pas une solution unique ; « Easy » et « Facile » faisaient doublon.
- Mode crayon : le pavé ne faisait **rien** et les notes ne s'affichaient pas.
- Pause : seul le `Stopwatch` reprenait, pas le minuteur ; le chrono continuait après avoir quitté la page.
- Mode Explosif : minuteur de 60 s qui se déclenchait même après avoir quitté la partie (`Device.StartTimer` obsolète).
- Mode Invisible : **tout** le texte devenait transparent, y compris tes chiffres → injouable.
- Modes Chrono et Énigme : aucune logique réelle ; Enfants : couleurs écrasées par la surbrillance.
- « Résoudre » échouait si la grille contenait une erreur du joueur.
- « Recommencer » remettait le compteur à 0 mais pas le `Stopwatch` utilisé pour les stats.
- La surbrillance effaçait les couleurs vert/rouge des réponses.
- Routes Shell déclarées deux fois (ShellContent + `RegisterRoute`) ; page Paramètres inaccessible ; thème sans effet.
- Fond forcé en blanc dans `App.xaml.cs` (cassait le mode sombre) ; `MessagingCenter` obsolète.
- `FilePicker` lisait `FullPath` (échoue souvent sur Android avec `content://`) ; permission de stockage inutile.

---

## ⚠️ À savoir

- **Non compilé ici** : l'environnement utilisé n'a pas le SDK .NET. Le moteur (générateur, solveur, indices) a été
  testé via un portage fidèle (unicité, difficulté, déterminisme du défi du jour, < 1 s par grille), et le code a été
  vérifié structurellement (accolades, XAML, noms, ressources, membres). Si Visual Studio signale une erreur, elle
  devrait être ponctuelle : envoie-la et je la corrige.
- **Sécurité** : le fichier `my-release-key.keystore` et ses mots de passe (`123456789`) sont dans le projet et le
  `.csproj`. Ne publie pas ce dépôt tel quel ; idéalement, change les mots de passe et sors-les du `.csproj`.
- `docs/apercu.png` est un rendu de maquette fidèle (mêmes palettes, même dessin de grille), pas une capture du téléphone.
