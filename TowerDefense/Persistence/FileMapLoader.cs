using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using TowerDefense.Model.Core;
using TowerDefense.Model.Map;
using TowerDefense.Model.Persistence;

namespace TowerDefense.Persistence;

public class FileMapLoader : IMapLoader
{
    public GameMap LoadMap(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            throw new ArgumentException("Le chemin du fichier de Map ne peut pas être vide", nameof(filePath));
        }

        if (!File.Exists(filePath))
        {
            throw new FileNotFoundException(
                string.Format("Le fichier de Map est introuvable : '{0}'", filePath),
                filePath);
        }

        int width = -1;
        int height = -1;
        int startingGold = -1;
        int baseHealth = -1;
        List<string> gridRows = new List<string>();
        List<WorldPosition> waypoints = new List<WorldPosition>();
        bool isReadingGrid = false;

        try
        {
            using (StreamReader reader = new StreamReader(filePath))
            {
                int lineNumber = 0;
                string? rawLine;
                while ((rawLine = reader.ReadLine()) != null)
                {
                    lineNumber++;
                    string trimmedLine = rawLine.Trim();

                    if (string.IsNullOrEmpty(trimmedLine))
                    {
                        continue;
                    }

                    if (trimmedLine.Equals("GRID_START", StringComparison.OrdinalIgnoreCase))
                    {
                        isReadingGrid = true;
                        continue;
                    }

                    if (trimmedLine.Equals("GRID_END", StringComparison.OrdinalIgnoreCase))
                    {
                        isReadingGrid = false;
                        continue;
                    }

                    if (isReadingGrid)
                    {
                        gridRows.Add(trimmedLine);
                        continue;
                    }

                    if (trimmedLine.StartsWith("//"))
                    {
                        continue;
                    }

                    string[] parts = trimmedLine.Split(';');
                    string directive = parts[0].Trim().ToUpperInvariant();

                    switch (directive)
                    {
                        case "WIDTH":
                            ValidatePartCount(parts, 2, lineNumber, filePath);
                            width = int.Parse(parts[1].Trim(), CultureInfo.InvariantCulture);
                            break;

                        case "HEIGHT":
                            ValidatePartCount(parts, 2, lineNumber, filePath);
                            height = int.Parse(parts[1].Trim(), CultureInfo.InvariantCulture);
                            break;

                        case "STARTING_GOLD":
                            ValidatePartCount(parts, 2, lineNumber, filePath);
                            startingGold = int.Parse(parts[1].Trim(), CultureInfo.InvariantCulture);
                            break;

                        case "BASE_HEALTH":
                            ValidatePartCount(parts, 2, lineNumber, filePath);
                            baseHealth = int.Parse(parts[1].Trim(), CultureInfo.InvariantCulture);
                            break;

                        case "WAYPOINT":
                            ValidatePartCount(parts, 3, lineNumber, filePath);
                            int column = int.Parse(parts[1].Trim(), CultureInfo.InvariantCulture);
                            int row = int.Parse(parts[2].Trim(), CultureInfo.InvariantCulture);
                            waypoints.Add(GeometryHelper.GridToWorldCenter(new GridPosition(column, row)));
                            break;

                        default:
                            throw new FormatException(
                                string.Format("Directive inconnue '{0}' à la ligne {1} dans '{2}'.", directive, lineNumber, filePath));
                    }
                }
            }

            if (isReadingGrid)
            {
                throw new FormatException("Balise 'GRID_END' manquante dans le fichier de carte");
            }

            if (width <= 0 || height <= 0 || startingGold < 0 || baseHealth <= 0)
            {
                throw new FormatException("En-tête incomplete ou invalide (WIDTH, HEIGHT, STARTING_GOLD, BASE_HEALTH requis)");
            }

            if (gridRows.Count != height)
            {
                throw new FormatException(
                    string.Format("Nombre de lignes de grille ({0}) différent de HEIGHT ({1})", gridRows.Count, height));
            }

            CellType[,] cellTypes = new CellType[width, height];
            for (int row = 0; row < height; row++)
            {
                string rowText = gridRows[row];
                if (rowText.Length != width)
                {
                    throw new FormatException(
                        string.Format("Longueur de la ligne de grille {0} ({1}) différente de WIDTH ({2})", row, rowText.Length, width));
                }

                for (int column = 0; column < width; column++)
                {
                    cellTypes[column, row] = ParseCellSymbol(rowText[column], column, row);
                }
            }

            EnemyPath enemyPath = new EnemyPath(waypoints);
            return new GameMap(width, height, cellTypes, enemyPath, startingGold, baseHealth);
        }
        catch (Exception exception) when (exception is FormatException || exception is OverflowException || exception is ArgumentException)
        {
            throw new InvalidDataException(
                string.Format("Erreur de format dans le fichier de map '{0}' : {1}", filePath, exception.Message),
                exception);
        }
    }

    private static void ValidatePartCount(string[] parts, int expectedCount, int lineNumber, string filePath)
    {
        if (parts.Length != expectedCount)
        {
            throw new FormatException(
                string.Format("Ligne {0} invalide dans '{1}' : {2} éléments attendu", lineNumber, filePath, expectedCount));
        }
    }

    private static CellType ParseCellSymbol(char symbol, int column, int row)
    {
        switch (symbol)
        {
            case 'S':
                return CellType.Spawn;
            case '.':
                return CellType.Path;
            case '#':
                return CellType.Buildable;
            case 'X':
                return CellType.Blocked;
            case 'B':
                return CellType.Base;
            default:
                throw new FormatException(
                    string.Format("Symbole de case inconnu '{0}' aux coordonnées ({1}, {2}).", symbol, column, row));
        }
    }
}