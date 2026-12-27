using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using PPPredictor.Core.DataType;
using PPPredictor.Utilities;
using static PPPredictor.Core.DataType.Enums;

namespace PPPredictor.UnitTest
{
    [TestClass]
    public class PredictionDisplayTests
    {
        [TestMethod]
        public void RankedMapCanPublishRawPpBeforeGainIsKnown()
        {
            var info = new LeaderBoardGameplayInfo { leaderboard = Leaderboard.BeatLeader, isRanked = true, maxPP = 300 };
            info.SetPrediction(null, new PPGainResult(), rawCached: false);
            var unavailable = Serialize(info);
            Assert.IsTrue(unavailable.Value<bool>("isRanked"));
            Assert.IsNull(unavailable.Property("pp"));
            Assert.IsNull(unavailable.Property("ppGain"));
            Assert.IsNull(unavailable.Property("maxPP"));

            info.SetPrediction(200, new PPGainResult(), rawCached: false);
            var rawOnly = Serialize(info);
            Assert.AreEqual(200d, rawOnly.Value<double>("pp"));
            Assert.IsNull(rawOnly.Property("ppGain"));
            Assert.AreEqual("—", PredictionText.Format(info.ppGain, "F2", "pp", info.isPpGainCached));
        }

        [TestMethod]
        public void KnownZeroRemainsNumericAndCachedValuesAreMarked()
        {
            var info = new LeaderBoardGameplayInfo { isRanked = true, maxPP = 300 };
            var noGain = new PPGainResult(1000, 0, 0, PPGainCalculationType.Weighted);
            info.SetPrediction(0, noGain, rawCached: false);
            var fresh = Serialize(info);
            Assert.AreEqual(0d, (double)fresh["pp"]);
            Assert.AreEqual(0d, (double)fresh["ppGain"]);
            Assert.IsFalse(fresh.Value<bool>("isPpGainCached"));
            Assert.AreEqual("0pp", PredictionText.Format(info.ppGain, "+0.##;-0.##;0", "pp", info.isPpGainCached));

            info.SetPrediction(0, noGain, rawCached: true);
            var cached = Serialize(info);
            Assert.IsTrue(cached.Value<bool>("isPpCached"));
            Assert.IsTrue(cached.Value<bool>("isPpGainCached"));
            Assert.AreEqual(0d, (double)cached["ppGain"]);
            Assert.AreEqual("~0pp", PredictionText.Format(info.ppGain, "+0.##;-0.##;0", "pp", info.isPpGainCached));

            info.SetPrediction(0, new PPGainResult(), rawCached: true);
            var invalidated = Serialize(info);
            Assert.IsTrue(invalidated.Value<bool>("isPpCached"));
            Assert.IsFalse(invalidated.Value<bool>("isPpGainCached"));
            Assert.IsNull(invalidated.Property("ppGain"));
        }

        [TestMethod]
        public void OverlayIdentifiesPPv3WithoutChangingLegacyPayload()
        {
            var info = new LeaderBoardGameplayInfo { leaderboard = Leaderboard.ScoreSaber };
            Assert.IsNull(Serialize(info).Property("realmId"));
            info.IsScoreSaberV3 = true;
            var v3 = Serialize(info);
            Assert.AreEqual("ScoreSaber", v3.Value<string>("leaderboardName"));
            Assert.AreEqual(2, v3.Value<int>("realmId"));
            Assert.IsNull(v3.Property("pp"));
        }

        private static JObject Serialize(LeaderBoardGameplayInfo info)
        {
            var message = new MessageContainer { messageType = "OnGameplayInfoChanged", payload = { new SimplifiedData(info) } };
            return (JObject)JObject.Parse(JsonConvert.SerializeObject(message))["payload"][0];
        }
    }
}
