using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

public class ItemJsonImporterWindow : EditorWindow
{
    [Serializable]
    private class ItemJsonCollection
    {
        public ItemJsonEntry[] items;
    }

    [Serializable]
    private class ItemJsonEntry
    {
        public string id;
        public string itemName;
        public string itemType;
        public int value;
        public string description;
    }

    private TextAsset jsonAsset;
    private string externalFilePath = "";
    private string outputFolder = "Assets/ScriptableObjects/Items";
    private string statusLog = "Выберите JSON-файл (TextAsset или с диска) и нажмите «Импортировать».";
    private MessageType statusType = MessageType.Info;

    [MenuItem("Tools/Cabbage Game/Item JSON Importer")]
    public static void OpenWindow()
    {
        ItemJsonImporterWindow window = GetWindow<ItemJsonImporterWindow>("Item JSON Importer");
        window.minSize = new Vector2(440f, 300f);
    }

    private void OnGUI()
    {
        GUILayout.Label("Импорт ScriptableObject предметов из JSON", EditorStyles.boldLabel);
        EditorGUILayout.Space(6);

        jsonAsset = (TextAsset)EditorGUILayout.ObjectField("JSON TextAsset", jsonAsset, typeof(TextAsset), false);

        EditorGUILayout.BeginHorizontal();
        externalFilePath = EditorGUILayout.TextField("Или путь к файлу", externalFilePath);
        if (GUILayout.Button("Обзор...", GUILayout.Width(80)))
        {
            string selected = EditorUtility.OpenFilePanel("Выбрать JSON-файл предметов", Application.dataPath, "json");
            if (!string.IsNullOrEmpty(selected))
            {
                externalFilePath = selected;
                jsonAsset = null;
            }
        }
        EditorGUILayout.EndHorizontal();

        outputFolder = EditorGUILayout.TextField("Папка сохранения", outputFolder);
        EditorGUILayout.Space(10);

        if (GUILayout.Button("Импортировать предметы", GUILayout.Height(34)))
        {
            ImportItems();
        }

        EditorGUILayout.Space(10);
        EditorGUILayout.HelpBox(statusLog, statusType);
    }

    private void ImportItems()
    {
        string rawJson;
        try
        {
            if (jsonAsset != null)
            {
                rawJson = jsonAsset.text;
            }
            else if (!string.IsNullOrEmpty(externalFilePath) && File.Exists(externalFilePath))
            {
                rawJson = File.ReadAllText(externalFilePath);
            }
            else
            {
                SetStatus("Ошибка: файл не выбран или не существует.", MessageType.Error);
                return;
            }
        }
        catch (Exception ex)
        {
            SetStatus($"Ошибка чтения файла: {ex.Message}", MessageType.Error);
            return;
        }

        if (string.IsNullOrWhiteSpace(rawJson))
        {
            SetStatus("Ошибка: JSON-файл пуст.", MessageType.Error);
            return;
        }

        ItemJsonCollection collection;
        try
        {
            collection = JsonUtility.FromJson<ItemJsonCollection>(rawJson);
        }
        catch (Exception ex)
        {
            SetStatus($"Некорректный синтаксис JSON:\n{ex.Message}", MessageType.Error);
            return;
        }

        if (collection == null || collection.items == null || collection.items.Length == 0)
        {
            SetStatus("Ошибка: в JSON отсутствует массив \"items\" или он пустой.", MessageType.Error);
            return;
        }

        if (!outputFolder.StartsWith("Assets"))
        {
            SetStatus("Ошибка: папка сохранения должна начинаться с \"Assets\".", MessageType.Error);
            return;
        }

        EnsureFolderExists(outputFolder);

        // Индексируем существующие ItemData по id, чтобы избежать дубликатов
        Dictionary<string, ItemData> existingById = new Dictionary<string, ItemData>(StringComparer.OrdinalIgnoreCase);
        string[] guids = AssetDatabase.FindAssets("t:ItemData");
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            ItemData asset = AssetDatabase.LoadAssetAtPath<ItemData>(path);
            if (asset != null && !string.IsNullOrEmpty(asset.Id) && !existingById.ContainsKey(asset.Id))
            {
                existingById.Add(asset.Id, asset);
            }
        }

        int created = 0;
        int updated = 0;
        int skipped = 0;
        List<string> warnings = new List<string>();
        HashSet<string> seenInCurrentFile = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        for (int i = 0; i < collection.items.Length; i++)
        {
            ItemJsonEntry entry = collection.items[i];
            if (entry == null)
            {
                skipped++;
                warnings.Add($"Запись #{i}: null.");
                continue;
            }

            if (string.IsNullOrWhiteSpace(entry.id) || string.IsNullOrWhiteSpace(entry.itemName))
            {
                skipped++;
                warnings.Add($"Запись #{i}: пустой id или itemName.");
                continue;
            }

            if (!seenInCurrentFile.Add(entry.id))
            {
                skipped++;
                warnings.Add($"Запись '{entry.id}': дубликат id внутри самого JSON.");
                continue;
            }

            if (!Enum.TryParse(entry.itemType, true, out ItemType parsedType))
            {
                skipped++;
                warnings.Add($"Запись '{entry.id}': неизвестный itemType '{entry.itemType}' (допустимо: Cabbage, RepairMaterial).");
                continue;
            }

            if (entry.value <= 0)
            {
                skipped++;
                warnings.Add($"Запись '{entry.id}': value должен быть > 0.");
                continue;
            }

            if (existingById.TryGetValue(entry.id, out ItemData existingAsset))
            {
                existingAsset.Configure(entry.id, entry.itemName, parsedType, entry.value, entry.description);
                EditorUtility.SetDirty(existingAsset);
                updated++;
            }
            else
            {
                ItemData newAsset = ScriptableObject.CreateInstance<ItemData>();
                newAsset.Configure(entry.id, entry.itemName, parsedType, entry.value, entry.description);

                string safeFileName = string.Join("_", entry.id.Split(Path.GetInvalidFileNameChars()));
                string assetPath = $"{outputFolder}/{safeFileName}.asset";
                AssetDatabase.CreateAsset(newAsset, assetPath);
                existingById[entry.id] = newAsset;
                created++;
            }
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        string summary = $"Импорт завершён! Создано: {created}, Обновлено: {updated}, Пропущено: {skipped}.";
        if (warnings.Count > 0)
        {
            summary += "\nПредупреждения:\n- " + string.Join("\n- ", warnings);
            SetStatus(summary, MessageType.Warning);
        }
        else
        {
            SetStatus(summary, MessageType.Info);
        }
    }

    private void SetStatus(string message, MessageType type)
    {
        statusLog = message;
        statusType = type;
    }

    private static void EnsureFolderExists(string folderPath)
    {
        string[] parts = folderPath.Split('/');
        string current = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string next = $"{current}/{parts[i]}";
            if (!AssetDatabase.IsValidFolder(next))
                AssetDatabase.CreateFolder(current, parts[i]);
            current = next;
        }
    }
}