using System;
using System.Collections.Generic;
using ShuffleCats.Car.Input;
using ShuffleCats.Car.Subscribers;
using ShuffleCats.UI.UIHandlers;
using ShuffleCats.Yandex;
using UnityEngine;
using Stage = ShuffleCats.LevelManagers.Tutorial.TutorialController.Stage;

namespace ShuffleCats.LevelManagers.Tutorial
{
    internal sealed class TutorialInteraction
    {
        private readonly Dictionary<ClickDetector, bool> InitialInput = new();
        private readonly UIPanel[] Panels;
        private readonly Action TargetClicked;

        private TutorialInteraction(
            OptionsUI options,
            UIPanel[] panels,
            RectTransform safeRoot,
            IReadOnlyList<Subscriber> cats,
            Action onTargetClicked)
        {
            Options = options;
            CapacityIndicator = safeRoot.Find("CatsCounterPanel/Counter/BgIconPrimary") as RectTransform;
            Panels = panels;
            TargetClicked = onTargetClicked;

            foreach (Subscriber cat in cats)
            {
                if (cat != null && cat.Clicks != null)
                    InitialInput[cat.Clicks] = cat.Clicks.InteractionAllowed;
            }
        }

        public OptionsUI Options { get; }

        public RectTransform CapacityIndicator { get; }

        public Subscriber Target { get; private set; }

        public static bool TryCreate(
            Canvas canvas,
            OptionsUI options,
            UIPanel[] panels,
            IReadOnlyList<Subscriber> cats,
            Action onTargetClicked,
            out TutorialInteraction interaction)
        {
            interaction = null;
            if (options == null || panels == null ||
                !canvas.TryGetComponent(out ResponsiveGameUI ui) || ui.SafeRoot == null)
                return false;

            interaction = new TutorialInteraction(options, panels, ui.SafeRoot, cats, onTargetClicked);
            return true;
        }

        public bool IsGameplayVisible(TutorialController.Stage stage)
        {
            bool guidingSettings = (stage == Stage.OpenSettings || stage == Stage.Restart)
                && Options.IsVisible;

            bool readingExample = (stage == Stage.FullTrack || stage == Stage.Blocked)
                && YandexSdk.IsOnlyTutorialPaused;

            if ((YandexSdk.IsPaused || Time.timeScale <= 0) && readingExample == false
                && (guidingSettings && YandexSdk.IsOnlyOptionsPaused) == false)
                return false;

            return ArePanelsClear(guidingSettings);
        }

        public void SetTarget(Subscriber target)
        {
            if (Target != null && Target.Clicks != null)
                Target.Clicks.Clicked -= TargetClicked;

            Target = target;

            if (Target != null && Target.Clicks != null)
                Target.Clicks.Clicked += TargetClicked;
        }

        public void AllowOnly(Subscriber target)
        {
            foreach (var pair in InitialInput)
            {
                if (pair.Key != null)
                    pair.Key.InteractionAllowed = pair.Value && target != null && pair.Key == target.Clicks;
            }
        }

        public void RestoreInput()
        {
            SetTarget(null);
            foreach (var pair in InitialInput)
            {
                if (pair.Key != null)
                    pair.Key.InteractionAllowed = pair.Value;
            }
        }

        private bool ArePanelsClear(bool allowSettings)
        {
            foreach (UIPanel panel in Panels)
            {
                if (panel != null && panel.BlocksGameplay && !(allowSettings && panel == Options))
                    return false;
            }

            return true;
        }
    }
}
