using System;
using Stage = ShuffleCats.LevelManagers.Tutorial.TutorialController.Stage;

namespace ShuffleCats.LevelManagers.Tutorial
{
    internal readonly struct TutorialLesson
    {
        public const int MatchingLevel = 1;
        public const int HintsLevel = 3;

        private const int DeadlockLevel = 2;
        private const int DemonstrationCats = 2;

        private const string BasketsBody =
            "Here, cats leave other colors and collect their own. A cat leaves the track once all " +
            "its yarn matches.";

        private const string FullTrackBody =
            "{0}/{0}: all places are occupied. Another cat can enter only after a cat on the track " +
            "collects all its yarn and leaves.";

        private const string BlockedBody =
            "The green cats need green yarn, but the basket holds blue yarn. Their yarn is on the " +
            "blue cat, which cannot enter the full track. Let's restart.";

        private TutorialLesson(int step, string title, string body)
        {
            Step = step;
            Title = title;
            Body = body;
        }

        public string Title { get; }

        public string Body { get; }

        public int Step { get; }

        public static bool IsTutorialLevel(int level) => level is MatchingLevel or DeadlockLevel or HintsLevel;

        public static bool CanDemonstrateDeadlock(int capacity) => capacity == DemonstrationCats;

        public static int GetTotalSteps(int level, int capacity) => level switch
        {
            MatchingLevel => GetForStage(Stage.LastCat).Step,
            DeadlockLevel when CanDemonstrateDeadlock(capacity) => GetForStage(Stage.PracticeLast).Step,
            DeadlockLevel => GetForStage(Stage.Capacity).Step,
            HintsLevel => GetForStage(Stage.Hint).Step,
            _ => throw new ArgumentOutOfRangeException(nameof(level)),
        };

        public static TutorialLesson GetForStage(Stage stage, bool hintsEnabled = true) => stage switch
        {
            Stage.FirstCat => new(
                1,
                "Match the yarn!",
                "Each cat needs yarn of its own color. Tap this cat: the path in front of it is clear."),
            Stage.Baskets => new(
                2,
                "These are the baskets",
                BasketsBody),
            Stage.LastCat => new(
                3,
                "Help the other cat",
                "Now send this cat to collect its own color. Clear every cat to finish the level."),
            Stage.Capacity => new(
                1,
                "Read the track counter",
                "0/{0} means the track is empty. The number on the right is the limit."),
            Stage.DemoFirst => new(
                2,
                "Let's try an example",
                "Send this green cat. We'll try filling both places with green cats to see what happens."),
            Stage.DemoSecond => new(
                2,
                "Fill the second place",
                "Send the other green cat too. Both track places will be occupied, leaving the blue cat here."),
            Stage.FullTrack => new(
                3,
                "The track is full",
                FullTrackBody),
            Stage.Blocked => new(
                4,
                "Now the track is stuck",
                BlockedBody),
            Stage.OpenSettings => new(
                5,
                "Open Settings",
                "Tap the gear. The Restart button is inside Settings."),
            Stage.Restart => new(
                6,
                "Restart this level",
                "Tap Restart. Then we'll try an order that frees the track."),
            Stage.PracticeFirst => new(
                7,
                "Try a different order",
                "Start with this green cat. This time, keep the second track place for the blue cat."),
            Stage.PracticeBlue => new(
                8,
                "Now send the blue cat",
                "The green cat needs green yarn to leave the track. Send the blue cat carrying that yarn."),
            Stage.PracticeLast => new(
                9,
                "Send the last cat!",
                "A track space is free! Tap the last cat. Clear every cat to complete the level."),
            Stage.Hint => new(1, "Need a hint?", GetHintBody(hintsEnabled)),
            _ => throw new ArgumentOutOfRangeException(nameof(stage)),
        };

        private static string GetHintBody(bool hintsEnabled) => hintsEnabled
            ? "Tap the light bulb to highlight a cat you can send next. Use it whenever you need help."
            : "The light bulb highlights a cat you can send next. Hints are off; you can turn " +
              "them on in Settings.";
    }
}
