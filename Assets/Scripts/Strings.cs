using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;

/// <summary>
/// Interface text in each language, looked up by key for GameLanguage.Code (English if a
/// key or language is missing). Arguments fill {0}, {1} as in string.Format.
/// Wording avoids number-dependent grammar (Russian plurals, Turkmen ordinal suffixes).
/// </summary>
public static class Strings
{
    // Constant data, never changed at runtime, so there's nothing to reset between Play sessions.
    [NoAutoStaticsCleanup]
    private static readonly Dictionary<string, Dictionary<string, string>> Table =
        new Dictionary<string, Dictionary<string, string>>
    {
        ["en"] = new Dictionary<string, string>
        {
            ["progress"] = "{0} of {1} levels complete",
            ["start"] = "Start Level {0}",
            ["continue"] = "Continue Level {0}",
            ["all_done"] = "All levels done!",
            ["levels"] = "Levels",
            ["back"] = "Back",
            ["locked"] = "Locked",
            ["done"] = "Done",
            ["play"] = "Play",
            ["coins"] = "Coins {0}",
            ["menu"] = "Menu",
            ["level"] = "Level {0}",
            ["bonus_count"] = "Bonus words {0}",
            ["hint"] = "Hint\n<size=60%>{0} coins</size>",
            ["pick"] = "Pick\n<size=60%>{0} coins</size>",
            ["already_found"] = "Already found",
            ["not_a_word"] = "Not a word",
            ["bonus_word"] = "Bonus word!",
            ["bonus_word_coins"] = "Bonus word! +{0}",
            ["need_coins"] = "Need {0} coins - find bonus words",
            ["pick_empty"] = "Pick an empty tile",
            ["pick_prompt"] = "Tap a tile to reveal it",
            ["level_complete"] = "Level {0}\ncomplete!",
            ["all_complete"] = "All levels\ncomplete!",
            ["next_level"] = "Next Level",
        },
        ["ru"] = new Dictionary<string, string>
        {
            ["progress"] = "Пройдено уровней: {0} из {1}",
            ["start"] = "Начать уровень {0}",
            ["continue"] = "Продолжить уровень {0}",
            ["all_done"] = "Все уровни пройдены!",
            ["levels"] = "Уровни",
            ["back"] = "Назад",
            ["locked"] = "Закрыт",
            ["done"] = "Пройден",
            ["play"] = "Играть",
            ["coins"] = "Монеты: {0}",
            ["menu"] = "Меню",
            ["level"] = "Уровень {0}",
            ["bonus_count"] = "Бонусные слова: {0}",
            ["hint"] = "Подсказка\n<size=60%>{0} монет</size>", // costs are 5 and 10: "монет" fits both
            ["pick"] = "Выбор\n<size=60%>{0} монет</size>",
            ["already_found"] = "Уже найдено",
            ["not_a_word"] = "Нет такого слова",
            ["bonus_word"] = "Бонусное слово!",
            ["bonus_word_coins"] = "Бонусное слово! +{0}",
            ["need_coins"] = "Нужно {0} монет — ищите бонусные слова",
            ["pick_empty"] = "Выберите пустую клетку",
            ["pick_prompt"] = "Нажмите на клетку, чтобы открыть букву",
            ["level_complete"] = "Уровень {0}\nпройден!",
            ["all_complete"] = "Все уровни\nпройдены!",
            ["next_level"] = "Дальше",
        },
        ["tk"] = new Dictionary<string, string>
        {
            ["progress"] = "Geçilen derejeler: {0} / {1}",
            ["start"] = "Başla · Dereje {0}",
            ["continue"] = "Dowam et · Dereje {0}",
            ["all_done"] = "Ähli derejeler geçildi!",
            ["levels"] = "Derejeler",
            ["back"] = "Yza",
            ["locked"] = "Gulply",
            ["done"] = "Geçildi",
            ["play"] = "Oýna",
            ["coins"] = "Teňňe: {0}",
            ["menu"] = "Menýu",
            ["level"] = "Dereje {0}",
            ["bonus_count"] = "Bonus sözler: {0}",
            ["hint"] = "Kömek\n<size=60%>{0} teňňe</size>",
            ["pick"] = "Saýla\n<size=60%>{0} teňňe</size>",
            ["already_found"] = "Eýýäm tapyldy",
            ["not_a_word"] = "Beýle söz ýok",
            ["bonus_word"] = "Bonus söz!",
            ["bonus_word_coins"] = "Bonus söz! +{0}",
            ["need_coins"] = "{0} teňňe gerek – bonus sözleri tap",
            ["pick_empty"] = "Boş öýjügi saýla",
            ["pick_prompt"] = "Harpy açmak üçin öýjüge bas",
            ["level_complete"] = "Dereje {0}\ngeçildi!",
            ["all_complete"] = "Ähli derejeler\ngeçildi!",
            ["next_level"] = "Indiki",
        },
    };

    public static string Get(string key, params object[] args)
    {
        if (!Table.TryGetValue(GameLanguage.Code, out var strings) || !strings.TryGetValue(key, out string text))
            text = Table["en"].TryGetValue(key, out string english) ? english : key;
        return args.Length > 0 ? string.Format(text, args) : text;
    }
}
