using Newtonsoft.Json.Linq;
using NUnit.Framework;
using ShuffleCats.GameManagers;
using ShuffleCats.Shopping;
using ShuffleCats.Yandex;
using UnityEngine;

namespace ShuffleCats.EditorTools
{
    public class SaveSnapshotTests
    {
        [Test]
        public void ExistingShopSeesRestoredPurchasesAndPreservesThemOnNextPurchase()
        {
            bool hadOwned = PlayerPrefs.HasKey(SaveKeys.ShopOwned);
            string original = PlayerPrefs.GetString(SaveKeys.ShopOwned);
            try
            {
                PlayerPrefs.SetString(SaveKeys.ShopOwned, "default");
                var shop = new ShopRepository(null);
                ShopInventory beforeRestore = shop.ReadInventory();
                PlayerPrefs.SetString(SaveKeys.ShopOwned, "default,restored");
                Assert.That(beforeRestore.IsOwned("restored"), Is.False);
                Assert.That(shop.ReadInventory().IsOwned("restored"), Is.True);
                shop.MarkOwned("new");
                Assert.That(
                    PlayerPrefs.GetString(SaveKeys.ShopOwned).Split(','),
                    Is.EquivalentTo(new[] { "default", "restored", "new" }));
            }
            finally
            {
                if (hadOwned)
                    PlayerPrefs.SetString(SaveKeys.ShopOwned, original);
                else
                    PlayerPrefs.DeleteKey(SaveKeys.ShopOwned);
                PlayerPrefs.Save();
            }
        }

        [Test]
        public void ReadsAndWritesCloudKeys()
        {
            const string json = @"{
                ""version"": 4, ""levelIndex"": 2, ""bestCompletedLevel"": 7, ""money"": 83,
                ""shopOwned"": ""cozy,picnic"", ""shopEquipped"": ""picnic"", ""shopSeeded"": 1,
                ""music"": 0, ""sfx"": 0, ""musicVolume"": 0.0, ""sfxVolume"": 0.75,
                ""hintsEnabled"": true, ""hintsChangedAt"": 1780000000123
            }";

            var snapshot = new SaveSnapshot { Version = 0 };
            JsonUtility.FromJsonOverwrite(json, snapshot);
            Assert.That(snapshot.MusicVolume, Is.Zero);
            Assert.That(snapshot.SfxVolume, Is.EqualTo(0.75f));
            Assert.That(snapshot.LevelIndex, Is.EqualTo(2));
            Assert.That(snapshot.Money, Is.EqualTo(83));

            JObject expected = JObject.Parse(json);
            JObject written = JObject.Parse(JsonUtility.ToJson(snapshot));
            foreach (var field in expected.Properties())
            {
                Assert.That(written.ContainsKey(field.Name), Is.True, field.Name);
                Assert.That(JToken.DeepEquals(written[field.Name], field.Value), Is.True, field.Name);
            }
        }
    }
}
