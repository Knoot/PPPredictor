using Newtonsoft.Json;
using PPPredictor.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using Zenject;
using static PPPredictor.Core.DataType.Enums;

namespace PPPredictor.Utilities
{
    internal class GamePlayMgr : IInitializable, IDisposable
    {
#pragma warning disable CS0649
        [Inject] private readonly ScoreController scoreController;
        [Inject] private readonly GameplayCoreSceneSetupData setupData;
        [Inject] private readonly PauseController pauseController;
        [Inject] private readonly BeatmapObjectManager beatmapObjectManager;
        [Inject] private readonly IPPPredictorMgr ppPredictorMgr;
#pragma warning restore CS0649

        private int maxPossibleScore = 0;
        private bool _levelFailed = false;
        private bool _levelPause = false;
        private int _noteCount = 0;
        private int _noteDone = 0;
        private bool _isSongStarted = false;
        private bool _isSongFinished = false;
        private GamePlayInfo gamePlayInfo;
        private LeaderBoardGameplayInfo scoreSaberV3;
        private bool disposed;

        public event EventHandler OnPaused;
        public event EventHandler OnResumed;
        public event EventHandler OnLastNoteHit;
        public event EventHandler OnFirstNoteHit;
        public event EventHandler OnSongStarted;
        public event EventHandler OnSongFinished;
        public event EventHandler<GamePlayInfo> OnGameplayInfoChanged;

        public void Initialize()
        {
            ppPredictorMgr.SetMenuAvailable(false);
            try
            {
                OverlayDataSubscribe();
                if (setupData.practiceSettings == null)
                {
                    SetupCounter();
                }
                OnSongStarted?.Invoke(this, null);
            }
            catch (Exception ex)
            {
                Plugin.ErrorPrint($"CounterInit Error: {ex.Message}");
            }
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            OnSongFinished?.Invoke(this, null);
            scoreController.scoreDidChangeEvent -= ScoreController_scoreDidChangeEvent;
            BS_Utils.Utilities.BSEvents.energyReachedZero -= BSEvents_energyReachedZero;
            pauseController.didPauseEvent -= PauseController_didPauseEvent;
            pauseController.didResumeEvent -= PauseController_didResumeEvent;
            beatmapObjectManager.noteWasCutEvent -= BeatmapObjectManager_noteWasCutEvent;
            beatmapObjectManager.noteWasMissedEvent -= BeatmapObjectManager_noteWasMissedEvent;
            OverlayDataUnsubscribe();
        }

        private async void SetupCounter()
        {
            try
            {
                try
                {
                    maxPossibleScore = ScoreModel.ComputeMaxMultipliedScoreForBeatmap(setupData.transformedBeatmapData);
                    scoreSaberV3 = ppPredictorMgr.CaptureScoreSaberV3(setupData.beatmapLevel, setupData.beatmapKey,
                        setupData.gameplayModifiers, maxPossibleScore);
                    await ppPredictorMgr.UpdateCurrentBeatMapInfos(setupData.beatmapLevel, setupData.beatmapKey);
                }
                catch (Exception ex)
                {
                    Plugin.ErrorPrint($"PPPCounter change selected Map: UpdateCurrentBeatMapInfos failed {ex.Message}");
                }

                if (disposed) return;
                pauseController.didPauseEvent += PauseController_didPauseEvent;
                pauseController.didResumeEvent += PauseController_didResumeEvent;
                beatmapObjectManager.noteWasCutEvent += BeatmapObjectManager_noteWasCutEvent;
                beatmapObjectManager.noteWasMissedEvent += BeatmapObjectManager_noteWasMissedEvent;

                _noteCount = setupData.transformedBeatmapData.cuttableNotesCount;

                gamePlayInfo = new GamePlayInfo();
                gamePlayInfo.scoreboardCount = GetActiveScoreboardsCount();
                if (ShowScoreSaber()) gamePlayInfo.lsInfo.Add(scoreSaberV3 ?? CreateLeaderboardInfo(Leaderboard.ScoreSaber));
                if (ShowBeatLeader()) gamePlayInfo.lsInfo.Add(CreateLeaderboardInfo(Leaderboard.BeatLeader));
                if (ShowHitBloq()) gamePlayInfo.lsInfo.Add(CreateLeaderboardInfo(Leaderboard.HitBloq));
                if (ShowAccSaber()) gamePlayInfo.lsInfo.Add(CreateLeaderboardInfo(Leaderboard.AccSaber));

                scoreController.scoreDidChangeEvent += ScoreController_scoreDidChangeEvent;
                BS_Utils.Utilities.BSEvents.energyReachedZero += BSEvents_energyReachedZero;
                CalculatePercentages();
            }
            catch (Exception ex)
            {
                Plugin.ErrorPrint($"SetupCounter Error: {ex.Message}");
            }
        }

        internal GamePlayInfo GetStatus()
        {
            return gamePlayInfo;
        }

        #region events
        private void BeatmapObjectManager_noteWasMissedEvent(NoteController noteController)
        {
            CheckNotesLeft(noteController);
        }

        private void BeatmapObjectManager_noteWasCutEvent(NoteController noteController, in NoteCutInfo noteCutInfo)
        {
            CheckNotesLeft(noteController);
        }

        private void CheckNotesLeft(NoteController noteController)
        {
            if (!_isSongFinished
                && noteController.noteData.gameplayType != NoteData.GameplayType.Bomb
                && noteController.noteData.gameplayType != NoteData.GameplayType.BurstSliderElement)
            {
                if(!_isSongStarted)
                {
                    OnFirstNoteHit?.Invoke(this, null);
                }
                _noteDone++;
                _isSongStarted = true;
                if (_noteDone >= _noteCount && Plugin.ProfileInfo.IsCounterGainSilentModeEnabled)
                {
                    _isSongFinished = true;
                    OnLastNoteHit?.Invoke(this, null);
                }
            }
        }

        private void BSEvents_energyReachedZero()
        {
            _levelFailed = true;
            if (scoreSaberV3 != null) CalculatePercentages();
        }
        private void ScoreController_scoreDidChangeEvent(int arg1, int arg2)
        {
            CalculatePercentages();
        }

        private void PauseController_didPauseEvent()
        {
            if (!_levelPause && _isSongStarted && !_isSongFinished)
            {
                _levelPause = true;
                CalculatePercentages();
            }
            if (Plugin.ProfileInfo.IsCounterGainSilentModeEnabled && !_isSongFinished)
            {
                OnPaused?.Invoke(this, null);
            }
        }

        private void PauseController_didResumeEvent()
        {
            if (Plugin.ProfileInfo.IsCounterGainSilentModeEnabled && !_isSongFinished)
            {
                OnResumed?.Invoke(this, null);
            }
        }
        #endregion
        private void CalculatePercentages()
        {
            try
            {
                double percentage = 0;
                switch (Plugin.ProfileInfo.CounterScoringType)
                {
                    case CounterScoringType.Global:
                        percentage = maxPossibleScore > 0 ? ((double)scoreController.multipliedScore / maxPossibleScore) * 100.0 : 0;
                        break;
                    case CounterScoringType.Local:
                        percentage = scoreController.immediateMaxPossibleMultipliedScore > 0 ? ((double)scoreController.multipliedScore / scoreController.immediateMaxPossibleMultipliedScore) * 100.0 : 0;
                        break;
                }
                CalculatePP(percentage);
            }
            catch (Exception ex)
            {
                Plugin.ErrorPrint($"CalculatePercentages Error: {ex.Message}");
            }
        }

        private void CalculatePP(double percentage)
        {
            foreach (LeaderBoardGameplayInfo gamePlayInfo in gamePlayInfo.lsInfo)
            {
                gamePlayInfo.percentage = percentage;
                var map = _levelFailed ? gamePlayInfo.failedBeatMapInfo : gamePlayInfo.modifiedBeatMapInfo;
                if (gamePlayInfo.IsScoreSaberV3)
                {
                    double value = Core.DataType.Curve.ScoreSaberV3Curve.Calculate(map, percentage, _levelFailed);
                    double? raw = value >= 0 && !double.IsInfinity(value) ? value : (double?)null;
                    var prediction = raw.HasValue ? gamePlayInfo.V3Gain?.Invoke(raw.Value) : null;
                    gamePlayInfo.SetPrediction(raw, prediction ?? Core.DataType.PPGainResult.Unknown, false);
                    continue;
                }
                double? pp = ppPredictorMgr.GetPPAtPercentageForCalculator(gamePlayInfo.leaderboard, percentage, _levelFailed, _levelPause, map);
                var gain = ppPredictorMgr.GetPPGainForCalculator(gamePlayInfo.leaderboard, pp);
                gamePlayInfo.SetPrediction(pp, gain, map?.MapInfoRefreshFailed == true);
                if (gamePlayInfo.maxPP == -1) gamePlayInfo.maxPP = ppPredictorMgr.GetMaxPPForCalculator(gamePlayInfo.leaderboard);
            }
            OnGameplayInfoChanged?.Invoke(this, gamePlayInfo);
        }

        #region calculations
        private LeaderBoardGameplayInfo CreateLeaderboardInfo(Leaderboard leaderboard)
        {
            return new LeaderBoardGameplayInfo
            {
                leaderboard = leaderboard,
                modifiedBeatMapInfo = ppPredictorMgr.GetModifiedBeatMapInfo(leaderboard, setupData.gameplayModifiers),
                failedBeatMapInfo = ppPredictorMgr.GetModifiedBeatMapInfo(leaderboard, setupData.gameplayModifiers, levelFailed: true),
                ppSuffix = ppPredictorMgr.GetPPSuffixForLeaderboard(leaderboard),
                targetPercentage = ppPredictorMgr.GetPercentage(),
                maxPP = ppPredictorMgr.GetMaxPPForCalculator(leaderboard),
                personalBest = ppPredictorMgr.GetPersonalBest(leaderboard),
                iconPath = ppPredictorMgr.GetMapPoolIcon(leaderboard),
                isRanked = ppPredictorMgr.IsRanked(leaderboard)
            };
        }

        private int GetActiveScoreboardsCount()
        {
            return new[] { ShowScoreSaber(), ShowBeatLeader(), ShowHitBloq(), ShowAccSaber() }.Count(func => func);
        }

        private bool ShowCounter(Leaderboard leaderboard)
        {
            return ppPredictorMgr.IsRanked(leaderboard) || !Plugin.ProfileInfo.CounterHideWhenUnranked;
        }

        private bool ShowScoreSaber()
        {
            return Plugin.ProfileInfo.IsScoreSaberEnabled && (scoreSaberV3 == null ? ShowCounter(Leaderboard.ScoreSaber)
                : scoreSaberV3.isRanked || !Plugin.ProfileInfo.CounterHideWhenUnranked);
        }

        private bool ShowBeatLeader()
        {
            return Plugin.ProfileInfo.IsBeatLeaderEnabled && ShowCounter(Leaderboard.BeatLeader);
        }

        private bool ShowHitBloq()
        {
            return Plugin.ProfileInfo.IsHitBloqEnabled && ShowCounter(Leaderboard.HitBloq);
        }

        private bool ShowAccSaber()
        {
            return Plugin.ProfileInfo.IsAccSaberEnabled && ShowCounter(Leaderboard.AccSaber);
        }
        #endregion

        #region overlay data
        private void OverlayDataSubscribe()
        {
            OnGameplayInfoChanged += GamePlayMgr_OnGameplayInfoChanged;
            OnPaused += GamePlayMgr_OnPaused;
            OnResumed += GamePlayMgr_OnResumed;
            OnLastNoteHit += GamePlayMgr_OnLastNoteHit;
            OnFirstNoteHit += GamePlayMgr_OnFirstNoteHit;
            OnSongStarted += GamePlayMgr_OnSongStarted;
            OnSongFinished += GamePlayMgr_OnSongFinished;
        }
        private void OverlayDataUnsubscribe()
        {
            OnGameplayInfoChanged -= GamePlayMgr_OnGameplayInfoChanged;
            OnPaused -= GamePlayMgr_OnPaused;
            OnResumed -= GamePlayMgr_OnResumed;
            OnLastNoteHit -= GamePlayMgr_OnLastNoteHit;
            OnFirstNoteHit -= GamePlayMgr_OnFirstNoteHit;
            OnSongStarted -= GamePlayMgr_OnSongStarted;
            OnSongFinished -= GamePlayMgr_OnSongFinished;
        }

        private void GamePlayMgr_OnSongFinished(object sender, EventArgs e)
        {
            SendOverlayEvent("OnSongFinished");
        }

        private void GamePlayMgr_OnSongStarted(object sender, EventArgs e)
        {
            SendOverlayEvent("OnSongStarted");
        }

        private void GamePlayMgr_OnFirstNoteHit(object sender, EventArgs e)
        {
            SendOverlayEvent("OnFirstNoteHit");
        }

        private void GamePlayMgr_OnLastNoteHit(object sender, EventArgs e)
        {
            SendOverlayEvent("OnLastNoteHit");
        }

        private void GamePlayMgr_OnResumed(object sender, EventArgs e)
        {
            SendOverlayEvent("OnResumed");
        }

        private void GamePlayMgr_OnPaused(object sender, EventArgs e)
        {
            SendOverlayEvent("OnPaused");
        }

        private void GamePlayMgr_OnGameplayInfoChanged(object sender, GamePlayInfo e)
        {
            var overlay = ppPredictorMgr.WebsocketMgr.OverlayServer;
            if (!overlay.HasClients) return;
            List<SimplifiedData> lsSimplifiedData = new List<SimplifiedData>();
            foreach (var item in e.lsInfo)
            {
                lsSimplifiedData.Add(new SimplifiedData(item));
            }
            MessageContainer message = new MessageContainer() { messageType = "OnGameplayInfoChanged", payload= lsSimplifiedData };
            overlay.SendData(() => JsonConvert.SerializeObject(message), replaceable: true);
        }

        private void SendOverlayEvent(string type)
        {
            var overlay = ppPredictorMgr.WebsocketMgr.OverlayServer;
            if (!overlay.HasClients) return;
            MessageContainer message = new MessageContainer() { messageType = type};
            overlay.SendData(() => JsonConvert.SerializeObject(message));
        }
        #endregion
    }

}
