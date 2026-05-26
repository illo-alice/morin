using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class GameLocalization
{
    private const string PlayerPrefsKey = "Game.Language";
    private static readonly Dictionary<string, string> RussianByEnglish = new(StringComparer.OrdinalIgnoreCase)
    {
        ["SOUND"] = "ЗВУК",
        ["BINDS"] = "КЛАВИШИ",
        ["LANGUAGE"] = "ЯЗЫК",
        ["LANGUAGE: RUSSIAN"] = "ЯЗЫК: RU",
        ["LANGUAGE: ENGLISH"] = "ЯЗЫК: EN",
        ["RUSSIAN"] = "РУС",
        ["ENGLISH"] = "ENG",
        ["NEW GAME"] = "НОВАЯ ИГРА",
        ["LOAD GAME"] = "ЗАГРУЗКА",
        ["CONTINUE"] = "ПРОДОЛЖИТЬ",
        ["SETTINGS"] = "ОПЦИИ",
        ["EXIT"] = "ВЫХОД",
        ["START GAME"] = "СТАРТ",
        ["BACK"] = "НАЗАД",
        ["RESET"] = "СБРОС",
        ["DELETE"] = "УДАЛИТЬ",
        ["PLAY"] = "ИГРАТЬ",
        ["OK"] = "ОК",
        ["CANCEL"] = "ОТМЕНА",
        ["Delete selected save?"] = "Удалить выбранное сохранение?",
        ["WORLD NAME"] = "МИР",
        ["WORLD SEED"] = "ЗЕРНО",
        ["NO SAVES"] = "НЕТ СОХР.",
        ["NO IMAGE"] = "НЕТ ИЗОБРАЖЕНИЯ",
        ["ARE YOU SURE TO DELETE THIS?"] = "УДАЛИТЬ?",
        ["Press [Enter] to start"] = "Нажмите [Enter], чтобы начать",
        ["MASTER"] = "ОБЩАЯ",
        ["MUSIC"] = "МУЗЫКА",
        ["SFX"] = "ЭФФЕКТЫ",
        ["UI"] = "ИНТЕРФЕЙС",
        ["AMBIENCE"] = "СРЕДА",
        ["KEY"] = "КЛАВИША",
        ["MAP"] = "КАРТА",
        ["ACTION"] = "ДЕЙСТВИЕ",
        ["PRESS KEY"] = "НАЖМИТЕ",
        ["SAVE"] = "СОХРАНЕНИЕ",
        ["SAVE AND EXIT"] = "\u0421\u041e\u0425\u0420\u0410\u041d\u0418\u0422\u042c \u0418 \u0412\u042b\u0419\u0422\u0418",
        ["YOU DIED"] = "\u0412\u042b \u0423\u041c\u0415\u0420\u041b\u0418",
        ["EXIT TO MENU"] = "\u0412\u042b\u0419\u0422\u0418 \u0412 \u041c\u0415\u041d\u042e",
        ["SEED"] = "ЗЕРНО",
        ["Clear"] = "Очистить",
        ["Build route"] = "Маршрут",
        ["Biomes"] = "Биомы",
        ["Select object on map"] = "Выберите объект",
        ["Start collecting"] = "Начать сбор",
        ["Collection limit reached"] = "Достигнут лимит сбора",
        ["Confirm"] = "Подтвердить",
        ["Transfer"] = "Передать",
        ["Available: 0"] = "Доступно: 0",
        ["All Ingredients:"] = "Ингредиенты:",
        ["Recipe:"] = "Рецепт:",
        ["M-PACK"] = "РЮКЗАК",
        ["Craft"] = "Крафт",
        ["Craft Button"] = "Крафт",
        ["Evidences"] = "Улики",
        ["Evidences Button"] = "Улики",
        ["Hints"] = "Подсказки",
        ["Hints Button"] = "Подсказки",
        ["Recipes"] = "Рецепты",
        ["Recipe Button"] = "Рецепты",
        ["Goals Button"] = "Цели",
        ["ingredient name composion is below:"] = "Состав ингредиента:",
        ["Used in"] = "Где нужно",
        ["Name"] = "Название",
        ["Ingredient Name"] = "Ингредиент",
        ["Evidence Name"] = "Улика",
        ["Next ingredient name"] = "Следующий",
        ["Generating world"] = "Генерация мира",
        ["Preparing..."] = "Подготовка...",
        ["Preparing player streaming"] = "Подготовка игрока",
        ["Player streaming ready"] = "Стриминг игрока готов",
        ["Preparing chunk"] = "Подготовка чанка",
        ["Generating chunk"] = "Генерация чанка",
        ["Chunk generation skipped"] = "Чанки пропущены",
        ["Chunk generation failed"] = "Ошибка чанка",
        ["Preparing goal generation"] = "Подготовка целей",
        ["Generating goals"] = "Генерация целей",
        ["Goal generation skipped"] = "Цели пропущены",
        ["Spawning player"] = "Создание игрока",
        ["Player spawned"] = "Игрок создан",
        ["Loading inventory"] = "Загрузка инвентаря",
        ["Inventory loaded"] = "Инвентарь загружен",
        ["Loading player position"] = "Загрузка позиции игрока",
        ["Player position loaded"] = "Позиция игрока загружена",
        ["Streaming barrier skipped"] = "Барьер стриминга пропущен",
        ["Streaming barrier ready"] = "Барьер стриминга готов",
        ["Pre-generation skipped"] = "Предгенерация пропущена",
        ["Generating ingredients"] = "Генерация ингредиентов",
        ["Generating minimap"] = "Генерация миникарты",
        ["Generating minimap background"] = "Генерация фона миникарты",
        ["Generating minimap borders"] = "Генерация границ миникарты",
        ["Applying minimap texture"] = "Применение текстуры миникарты",
        ["Applying minimap textures"] = "Применение текстур миникарты",
        ["Minimap generated"] = "Миникарта создана",
        ["Sampling minimap"] = "Сбор данных миникарты",
        ["Building region minimap"] = "Сборка карты регионов",
        ["Building biome minimap"] = "Сборка карты биомов",
        ["Building region borders"] = "Сборка границ регионов",
        ["Building biome borders"] = "Сборка границ биомов",
        ["Collection started"] = "Сбор начат",
        ["No ingredient needed"] = "Не требуется",
        ["House limit reached"] = "Достигнут лимит сбора",
        ["Sources"] = "Состав",
        ["Makes"] = "Получается",
        ["No active goals here"] = "Нет целей",
        ["Goals"] = "Цели",
        ["Select source region"] = "Выберите источник",
        ["Select target region"] = "Выберите цель",
        ["Energy registry missing"] = "Энергия не найдена",
        ["Enter energy amount"] = "Введите энергию",
        ["Not enough energy or route unavailable"] = "Нет энергии/маршрута",
        ["Transfer failed"] = "Передача не выполнена",
        ["Transferred energy"] = "Энергия передана",
        ["Source region"] = "Источник",
        ["Target region"] = "Цель",
        ["From region"] = "Из региона",
        ["To region"] = "В регион",
        ["select source"] = "выб. ист.",
        ["registry missing"] = "реестр не найден",
        ["at source"] = "в источнике",
        ["route unavailable"] = "нет пути",
        ["available"] = "дост.",
        ["cost"] = "x",
        ["Type"] = "Тип",
        ["Content"] = "Контент",
        ["Position"] = "Позиция",
        ["Biome"] = "Биом",
        ["Region ID"] = "Регион",
        ["Item"] = "Предмет",
        ["Mob"] = "Моб",
        ["Level"] = "Уровень",
        ["Spirit"] = "Дух",
        ["Cage"] = "Клетка",
        ["cage"] = "клетка",
        ["Furnace"] = "Печь",
        ["furnace"] = "печь",
        ["Funnel"] = "Воронка",
        ["funnel"] = "воронка",
        ["Energy Manipulator"] = "Манипулятор энергии",
        ["EnergyManipulator"] = "Манипулятор энергии",
        ["Building"] = "Здание",
        ["hold"] = "удержание",
        ["sec"] = "сек",
        ["Vibe"] = "Вайб",
        ["Electric"] = "Электро",
        ["Smile"] = "Улыбка",
        ["Purple"] = "Фиолетовый",
        ["Yellow"] = "Желтый",
        ["Red"] = "Красный",
        ["Weak"] = "Слабый",
        ["Normal"] = "Средний",
        ["Strong"] = "Сильный",
        ["Nutcracker"] = "Щелкунчик",
        ["RoboDog"] = "Робо-пёс",
        ["Clown"] = "Клоун",
        ["Black"] = "Чёрный",
        ["Deep Green"] = "Тёмно зеленый",
        ["Green"] = "Зеленый",
        ["White"] = "Белый",
        ["Cyan"] = "Бирюзовый",
        ["Orange"] = "Ораньжевый",
        ["Blue"] = "Синий",
    };

    private static readonly Dictionary<int, string> OriginalTextByInstanceId = new();
    private static readonly Dictionary<string, string> EnglishByRussian = BuildReverseDictionary();
    private static GameLanguage _language = LoadLanguage();

    public static GameLanguage Language => _language;
    public static bool IsRussian => _language == GameLanguage.Russian;
    public static event Action LanguageChanged;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Initialize()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    public static void SetLanguage(GameLanguage language)
    {
        if (_language == language)
            return;

        _language = language;
        UnityEngine.PlayerPrefs.SetString(PlayerPrefsKey, language.ToString());
        UnityEngine.PlayerPrefs.Save();
        LanguageChanged?.Invoke();
        ApplyToLoadedText();
    }

    public static string Translate(string text)
    {
        if (string.IsNullOrEmpty(text) || !IsRussian)
            return text;

        return TranslateToRussian(text);
    }

    public static string TranslateToRussian(string text)
    {
        if (string.IsNullOrEmpty(text))
            return text;

        return RussianByEnglish.TryGetValue(text.Trim(), out var translated) ? translated : text;
    }

    public static bool TryGetEnglishFromRussian(string text, out string englishText)
    {
        if (!string.IsNullOrEmpty(text) && EnglishByRussian.TryGetValue(text.Trim(), out englishText))
            return true;

        englishText = null;
        return false;
    }

    public static string TranslateEnum<T>(T value) where T : Enum
    {
        return Translate(value.ToString());
    }

    public static string TranslateLoadingMessage(string message)
    {
        if (string.IsNullOrEmpty(message) || !IsRussian)
            return message;

        if (RussianByEnglish.TryGetValue(message.Trim(), out var translated))
            return translated;

        if (message.StartsWith("Preparing chunk ", StringComparison.OrdinalIgnoreCase))
            return "Подготовка чанка " + message["Preparing chunk ".Length..];

        if (message.StartsWith("Generating chunk ", StringComparison.OrdinalIgnoreCase))
            return "Генерация чанка " + message["Generating chunk ".Length..];

        if (message.StartsWith("Chunk ", StringComparison.OrdinalIgnoreCase) &&
            message.EndsWith(" ready", StringComparison.OrdinalIgnoreCase))
            return "Чанк " + message["Chunk ".Length..^" ready".Length] + " готов";

        if (message.StartsWith("Preparing barrier for chunk ", StringComparison.OrdinalIgnoreCase))
            return "Подготовка барьера чанка " + message["Preparing barrier for chunk ".Length..];

        if (message.StartsWith("Barrier for chunk ", StringComparison.OrdinalIgnoreCase) &&
            message.EndsWith(" ready", StringComparison.OrdinalIgnoreCase))
            return "Барьер чанка " + message["Barrier for chunk ".Length..^" ready".Length] + " готов";

        if (message.StartsWith("Generated ingredient ", StringComparison.OrdinalIgnoreCase))
            return "Сгенерирован ингредиент " + message["Generated ingredient ".Length..];

        if (message.StartsWith("Generated ", StringComparison.OrdinalIgnoreCase) &&
            message.EndsWith(" ingredients", StringComparison.OrdinalIgnoreCase))
            return "Сгенерировано ингредиентов: " + message["Generated ".Length..^" ingredients".Length];

        if (message.StartsWith("Generated ", StringComparison.OrdinalIgnoreCase) &&
            message.EndsWith(" goals", StringComparison.OrdinalIgnoreCase))
            return "Сгенерировано целей: " + message["Generated ".Length..^" goals".Length];

        if (message.StartsWith("Pre-generated ", StringComparison.OrdinalIgnoreCase))
            return "Предгенерация: " + message["Pre-generated ".Length..];

        return message;
    }

    public static string TranslateGoalDisplayName(IGoal goal)
    {
        if (goal == null)
            return string.Empty;

        if (!IsRussian)
            return goal.DisplayName;

        return goal switch
        {
            BurnSpiritGoal burnGoal => FormatBurnSpiritGoal(burnGoal),
            HoldSpiritGoal holdGoal => FormatHoldSpiritGoal(holdGoal),
            DeliverEnergyGoal deliverGoal => FormatDeliverEnergyGoal(deliverGoal),
            _ => Translate(goal.DisplayName)
        };
    }

    public static void RegisterOriginal(TMP_Text text)
    {
        if (text == null)
            return;

        var id = text.GetInstanceID();
        if (!OriginalTextByInstanceId.ContainsKey(id))
            OriginalTextByInstanceId[id] = text.text;
    }

    public static void Apply(TMP_Text text)
    {
        if (text == null)
            return;

        RegisterOriginal(text);
        var id = text.GetInstanceID();
        var original = OriginalTextByInstanceId[id];
        var translatedOriginal = TranslateToRussian(original);

        if (text.text != original && text.text != translatedOriginal)
        {
            original = TryGetEnglishFromRussian(text.text, out var englishText) ? englishText : text.text;
            OriginalTextByInstanceId[id] = original;
            translatedOriginal = TranslateToRussian(original);
        }

        text.text = IsRussian ? translatedOriginal : original;
    }

    public static void SetText(TMP_Text text, string englishText)
    {
        if (text == null)
            return;

        OriginalTextByInstanceId[text.GetInstanceID()] = englishText;
        text.text = Translate(englishText);
    }

    public static void ApplyToLoadedText()
    {
        var texts = UnityEngine.Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None);

        for (var i = 0; i < texts.Length; i++)
            Apply(texts[i]);
    }

    private static GameLanguage LoadLanguage()
    {
        var raw = UnityEngine.PlayerPrefs.GetString(PlayerPrefsKey, GameLanguage.Russian.ToString());
        return Enum.TryParse(raw, out GameLanguage language) ? language : GameLanguage.Russian;
    }

    private static Dictionary<string, string> BuildReverseDictionary()
    {
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        foreach (var pair in RussianByEnglish)
        {
            if (!result.ContainsKey(pair.Value))
                result.Add(pair.Value, pair.Key);
        }

        return result;
    }

    private static string FormatBurnSpiritGoal(BurnSpiritGoal goal)
    {
        var spiritText = goal.SpiritType.HasValue
            ? $" {TranslateEnum(goal.SpiritType.Value)}"
            : string.Empty;
        var targetText = goal.FurnaceId.HasValue ? " в указанной печи" : string.Empty;

        return $"Сжечь {goal.Progress.FinishedValue:0.##}{spiritText} духов{targetText}";
    }

    private static string FormatHoldSpiritGoal(HoldSpiritGoal goal)
    {
        var spiritText = goal.SpiritType.HasValue
            ? $" {TranslateEnum(goal.SpiritType.Value)}"
            : string.Empty;
        var targetText = goal.CageId.HasValue ? " в указанной клетке" : string.Empty;

        return $"Удерживать {goal.Progress.FinishedValue:0.##}{spiritText} духов {goal.HoldTime:0.#} сек.{targetText}";
    }

    private static string FormatDeliverEnergyGoal(DeliverEnergyGoal goal)
    {
        var energyText = goal.EnergyType.HasValue
            ? $" {TranslateEnum(goal.EnergyType.Value)}"
            : string.Empty;
        var targetText = goal.FunnelId.HasValue ? "в указанную воронку" : "в воронку";

        return $"Доставить {goal.Progress.FinishedValue:0.##}{energyText} энергии {targetText}";
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        ApplyToLoadedText();
    }
}
