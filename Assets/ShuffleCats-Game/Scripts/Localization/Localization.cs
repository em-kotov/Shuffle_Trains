using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;
using UnityEngine.ResourceManagement.AsyncOperations;
using ShuffleCats.GameManagers;

#if !UNITY_EDITOR
using ShuffleCats.Yandex;
#endif

namespace ShuffleCats.Languages
{
    public static class Localization
    {
        public const string TableName = "Game UI";
        public const string Auto = "auto";

#if UNITY_EDITOR
        public const string EditorLanguageKey = "ShuffleCats.PreviewLanguage";
#endif

        private static readonly Dictionary<string, StringTable> Tables = new ();
        private static readonly List<AsyncOperationHandle<StringTable>> Handles = new ();
        private static readonly HashSet<string> RussianCodes = new () { "ru", "be", "kk", "uk", "uz" };

        public static event Action Changed;

        public static bool IsReady { get; private set; }

        public static string Preference => NormalizePreference(PlayerPrefs.GetString(SaveKeys.Language, Auto));

        public static string CurrentCode => LocalizationSettings.SelectedLocale?.Identifier.Code ?? "en";

        public static IEnumerator Initialize()
        {
            if (IsReady)
                yield break;

            yield return LocalizationSettings.InitializationOperation;

            foreach (Locale locale in LocalizationSettings.AvailableLocales.Locales)
            {
                var handle = LocalizationSettings.StringDatabase.GetTableAsync(TableName, locale);
                yield return handle;

                if (handle.Status != AsyncOperationStatus.Succeeded || handle.Result == null)
                {
                    Debug.LogError("Could not load UI translations for " + locale.Identifier.Code);
                    continue;
                }

                Addressables.ResourceManager.Acquire(handle);
                Handles.Add(handle);
                Tables[locale.Identifier.Code] = handle.Result;
            }

            IsReady = true;
            LocalizationSettings.SelectedLocaleChanged -= OnLocaleChanged;
            LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;
            ApplyPreference();
        }

        public static void Select(string preference)
        {
            preference = NormalizePreference(preference);
            PlayerPrefs.SetString(SaveKeys.Language, preference);
            PlayerPrefs.Save();
            var previous = LocalizationSettings.SelectedLocale;
            ApplyPreference();

            if (previous == LocalizationSettings.SelectedLocale)
                Changed?.Invoke();
        }

        public static string Get(string english)
        {
            if (string.IsNullOrEmpty(english))
                return english;

            if (Tables.TryGetValue(CurrentCode, out var table))
            {
                return table.GetEntry(english)?.LocalizedValue ?? english;
            }
            else
            {
                return english;
            }
        }

        public static bool HasKey(string english) => string.IsNullOrEmpty(english) == false
            && Tables.TryGetValue("en", out var table) && table.GetEntry(english) != null;

        public static string Format(string english, params object[] arguments) =>
            string.Format(Get(english), arguments);

        public static string NormalizePreference(string value)
        {
            if (string.IsNullOrWhiteSpace(value) || value == Auto)
                return Auto;

            return LocalizationSettings.AvailableLocales.GetLocale(value)?.Identifier.Code ?? Auto;
        }

        public static string ResolveCode(string languageCode)
        {
            if (string.IsNullOrWhiteSpace(languageCode))
                return "en";

            string code = languageCode.Trim().Replace('_', '-');
            var locale = LocalizationSettings.AvailableLocales.GetLocale(code);
            if (locale != null)
                return locale.Identifier.Code;

            string language = code.Split('-')[0].ToLowerInvariant();
            return RussianCodes.Contains(language) ? "ru" : "en";
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            LocalizationSettings.SelectedLocaleChanged -= OnLocaleChanged;

            foreach (var handle in Handles)
            {
                if (handle.IsValid())
                    Addressables.Release(handle);
            }

            Handles.Clear();
            Tables.Clear();
            IsReady = false;
            Changed = null;
        }

        private static void ApplyPreference()
        {
            if (IsReady == false)
                return;

            string code = Preference;

            if (code == Auto)
                code = DetectLanguageCode();

            var locale = LocalizationSettings.AvailableLocales.GetLocale(ResolveCode(code));

            if (locale != null)
                LocalizationSettings.SelectedLocale = locale;
        }

        private static string DetectLanguageCode()
        {
#if UNITY_EDITOR
            return UnityEditor.EditorPrefs.GetString(EditorLanguageKey, "ru");
#else
            if (YandexSdk.IsInitialized)
                return YandexSdk.Language;

            return new LocaleIdentifier(Application.systemLanguage).Code;
#endif
        }

        private static void OnLocaleChanged(Locale locale) => Changed?.Invoke();
    }
}
