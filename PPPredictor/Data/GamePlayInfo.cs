using Newtonsoft.Json;
using PPPredictor.Core.DataType;
using System;
using System.Collections.Generic;
using static PPPredictor.Core.DataType.Enums;

namespace PPPredictor.Utilities
{
    internal class GamePlayInfo
    {
        public int scoreboardCount = 0;
        public List<LeaderBoardGameplayInfo> lsInfo = new List<LeaderBoardGameplayInfo>();
    }

    internal class LeaderBoardGameplayInfo
    {
        public Leaderboard leaderboard { get; set; }
        public double? ppGain { get; private set; }
        public double? pp { get; private set; }
        public bool isPpCached { get; private set; }
        public bool isPpGainCached { get; private set; }
        public double maxPP { get; set; }
        public double targetPercentage { get; set; }
        public double percentage { get; set; }
        public PPPBeatMapInfo modifiedBeatMapInfo { get; set; }
        public PPPBeatMapInfo failedBeatMapInfo { get; set; }
        public string ppSuffix { get; set; }
        public double? personalBest { get; set; }
        public string iconPath { get; set; }
        public bool isRanked { get; set; }
        internal bool IsScoreSaberV3 { get; set; }
        internal Func<double, PPGainResult> V3Gain { get; set; }

        public void SetPrediction(double? rawPP, PPGainResult gain, bool rawCached)
        {
            pp = rawPP;
            ppGain = gain.HasGain ? Math.Round(gain.PpDisplayValue, 2) : (double?)null;
            isPpCached = pp.HasValue && rawCached;
            isPpGainCached = ppGain.HasValue && (isPpCached || gain.Status == PPGainStatus.Cached);
        }
    }

    internal class MessageContainer
    {
        public string messageType;
        public List<SimplifiedData> payload = new List<SimplifiedData>();
    }

    internal class SimplifiedData
    {
        public SimplifiedData(LeaderBoardGameplayInfo info)
        {
            leaderboardName = info.leaderboard.ToString();
            if (info.IsScoreSaberV3) realmId = 2;
            pp = info.pp;
            ppGain = info.ppGain;
            maxPP = pp.HasValue && info.maxPP >= 0 && !double.IsInfinity(info.maxPP) ? info.maxPP : (double?)null;
            targetPercentage = info.targetPercentage;
            percentage = info.percentage;
            ppSuffix = info.ppSuffix;
            personalBest = info.personalBest;
            iconPath = info.iconPath;
            isRanked = info.isRanked;
            isPpCached = info.isPpCached;
            isPpGainCached = info.isPpGainCached;
        }

        public string leaderboardName;
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public int? realmId;
        // Overlay clients may coerce JSON null to a numeric zero.
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public double? pp;
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public double? ppGain;
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public double? maxPP;
        public double targetPercentage;
        public double percentage;
        public string ppSuffix;
        public double? personalBest;
        public string iconPath;
        public bool isRanked;
        public bool isPpCached;
        public bool isPpGainCached;
    }
}
